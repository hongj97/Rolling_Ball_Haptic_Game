using System.Collections.Generic;
using UnityEngine;
using TMPro;

[ExecuteAlways]
public class PathChunkSpawner : MonoBehaviour
{
    public Transform player;
    public Transform chunkParent;
    public Material pathMaterial;
    public float chunkLength = 10f;
    public float pathWidth = 4.5f;
    public float minimumSafeWidth = 3f;
    public float curveStrength = 0.65f;
    public float maximumTurnAngle = 8f;
    public Vector2 curveAngleRange = new Vector2(-7f, 7f);
    public float curveSmoothness = 0.3f;
    public float maximumLateralOffset = 10f;
    public float centerReturnBias = 0.55f;
    public float curvePeriodInChunks = 6f;
    public float curveRandomness = 0.25f;
    public int maxConsecutiveTurnsInOneDirection = 2;
    public int easyStartChunks = 4;
    public float startingCurveMultiplier = 0.35f;
    public int samplesPerChunk = 8;
    public float pathY = 0.75f;
    public float pathThickness = 0.5f;
    public float hillSpawnFrequency = 0.22f;
    public float hillHeight = 0.75f;
    public float hillLength = 4.2f;
    public int safeStartChunks = 4;
    public float maxHillTurnAngle = 10f;
    public int chunksAhead = 8;
    public int chunksBehind = 3;
    public int startChunkCount = 4;
    public bool showCenterlineGizmos = true;
    public Color centerlineGizmoColor = new Color(0.1f, 0.85f, 1f, 1f);
    public float markerInterval = 10f;
    public float markerSideOffset = 0.8f;
    public float markerHeight = 1.35f;
    public GameObject boxObstaclePrefab;
    public GameObject cylinderObstaclePrefab;
    public GameObject coneObstaclePrefab;
    public float obstacleSpawnChance = 0.35f;
    public Vector3 obstacleSize = new Vector3(0.65f, 0.65f, 0.65f);
    public float obstacleScaleMin = 1.5f;  // 장애물 최소 배율 (랜덤 크기)
    public float obstacleScaleMax = 2.0f;  // 장애물 최대 배율 (랜덤 크기)
    public int obstacleCountPerChunk = 1;
    public int obstacleSafeStartChunks = 4;
    public float obstacleLanePadding = 0.8f;
    public float obstacleHillAvoidHeight = 0.15f;
    public float obstacleChancePer100m = 0.08f;
    public float maxObstacleSpawnChance = 0.9f;
    public float obstacleCountStepMeters = 300f;
    public HapticFeedbackPlayer haptics;
    public EndlessRunnerGameManager gameManager;

    private readonly Queue<GameObject> chunks = new Queue<GameObject>();
    private readonly Queue<Vector3[]> chunkCenterlines = new Queue<Vector3[]>();
    private int nextChunkIndex;
    private int cleanupIndex;
    private Vector3 nextStartPosition;
    private Vector3 currentForward = Vector3.forward;
    private float currentTurnAngle;
    private float previousTargetTurn;
    private int preferredTurnDirection = 1;
    private int consecutiveTurnsInDirection;
    private float curvePhase;
    private int chunksSinceLastHill;
    private Material signBoardMaterial;

    public float PathWidth
    {
        get { return Mathf.Max(pathWidth, minimumSafeWidth); }
    }

    public bool TryGetNearestCenterlinePoint(Vector3 position, out Vector3 center, out float halfWidth)
    {
        center = Vector3.zero;
        halfWidth = PathWidth * 0.5f;
        float bestDistance = float.MaxValue;
        bool found = false;

        foreach (Vector3[] centers in chunkCenterlines)
        {
            if (centers == null)
            {
                continue;
            }

            for (int i = 0; i < centers.Length; i++)
            {
                float distance = Vector2.SqrMagnitude(new Vector2(position.x - centers[i].x, position.z - centers[i].z));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    center = centers[i];
                    found = true;
                }
            }
        }

        return found;
    }

    public void ResetChunks()
    {
        while (chunks.Count > 0)
        {
            DestroyChunk(chunks.Dequeue());
        }

        chunkCenterlines.Clear();

        Transform parent = chunkParent != null ? chunkParent : transform;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name.StartsWith("Path_Chunk_"))
            {
                DestroyChunk(child.gameObject);
            }
        }

        nextChunkIndex = 0;
        cleanupIndex = 0;
        nextStartPosition = new Vector3(0f, pathY, -chunkLength * 0.5f);
        currentForward = Vector3.forward;
        currentTurnAngle = 0f;
        previousTargetTurn = 0f;
        preferredTurnDirection = Random.value < 0.5f ? -1 : 1;
        consecutiveTurnsInDirection = 0;
        curvePhase = Random.Range(0f, Mathf.PI * 2f);
        chunksSinceLastHill = 0;

        for (int i = 0; i < startChunkCount + chunksAhead; i++)
        {
            SpawnNextChunk();
        }
    }

    private void Start()
    {
        ResetChunks();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            EnsureEditorPreview();
            return;
        }

        if (player == null)
        {
            return;
        }

        float playerZ = player.position.z;
        while ((nextChunkIndex * chunkLength) - playerZ < chunksAhead * chunkLength)
        {
            SpawnNextChunk();
        }

        while (chunks.Count > 0 && playerZ - (cleanupIndex * chunkLength) > chunksBehind * chunkLength)
        {
            DestroyChunk(chunks.Dequeue());
            if (chunkCenterlines.Count > 0)
            {
                chunkCenterlines.Dequeue();
            }
            cleanupIndex++;
        }
    }

    private void EnsureEditorPreview()
    {
        Transform parent = chunkParent != null ? chunkParent : transform;
        if (parent != null && parent.childCount == 0)
        {
            ResetChunks();
        }
    }


    private void SpawnNextChunk()
    {
        float usableWidth = PathWidth;
        float minAngle = Mathf.Max(Mathf.Min(curveAngleRange.x, curveAngleRange.y) * curveStrength, -maximumTurnAngle);
        float maxAngle = Mathf.Min(Mathf.Max(curveAngleRange.x, curveAngleRange.y) * curveStrength, maximumTurnAngle);
        float targetTurn = ChooseBalancedTurn(minAngle, maxAngle);
        currentTurnAngle = Mathf.Lerp(currentTurnAngle, targetTurn, curveSmoothness);
        currentTurnAngle = Mathf.Clamp(currentTurnAngle, minAngle, maxAngle);
        previousTargetTurn = targetTurn;
        TrackTurnDirection(targetTurn);

        Vector3 startPosition = nextStartPosition;
        Vector3 startForward = currentForward.normalized;
        Vector3 endForward = Quaternion.Euler(0f, currentTurnAngle, 0f) * Vector3.forward;
        Vector3[] centers = BuildCurveCenters(startPosition, startForward, endForward);
        float[] heightOffsets = BuildHeightOffsets(Mathf.Abs(currentTurnAngle));

        GameObject chunk = new GameObject();
        chunk.name = "Path_Chunk_" + nextChunkIndex.ToString("000");
        chunk.transform.SetParent(chunkParent != null ? chunkParent : transform);
        chunk.transform.position = Vector3.zero;
        if (!Application.isPlaying)
        {
            chunk.hideFlags = HideFlags.DontSaveInEditor;
        }

        MeshFilter meshFilter = chunk.AddComponent<MeshFilter>();
        MeshRenderer renderer = chunk.AddComponent<MeshRenderer>();
        MeshCollider collider = chunk.AddComponent<MeshCollider>();
        Mesh mesh = BuildPathMesh(centers, heightOffsets, usableWidth);
        meshFilter.sharedMesh = mesh;
        collider.sharedMesh = mesh;
        if (renderer != null && pathMaterial != null)
        {
            renderer.sharedMaterial = pathMaterial;
        }

        SpawnDistanceMarkers(chunk, centers, heightOffsets, usableWidth);
        SpawnObstacles(chunk, centers, heightOffsets, usableWidth, Mathf.Abs(currentTurnAngle));

        nextStartPosition = centers[centers.Length - 1];
        currentForward = (centers[centers.Length - 1] - centers[centers.Length - 2]).normalized;
        chunks.Enqueue(chunk);
        chunkCenterlines.Enqueue(centers);
        nextChunkIndex++;
    }

    private float ChooseBalancedTurn(float minAngle, float maxAngle)
    {
        float wave = Mathf.Sin((nextChunkIndex / Mathf.Max(1f, curvePeriodInChunks)) * Mathf.PI * 2f + curvePhase);
        float randomNudge = Random.Range(-curveRandomness, curveRandomness);
        float offsetRatio = maximumLateralOffset <= 0.01f ? 0f : Mathf.Clamp(nextStartPosition.x / maximumLateralOffset, -1f, 1f);
        float centerCorrection = -offsetRatio * centerReturnBias;
        float ramp = easyStartChunks <= 0 ? 1f : Mathf.Lerp(startingCurveMultiplier, 1f, Mathf.Clamp01(nextChunkIndex / (float)easyStartChunks));
        float turn = (wave + randomNudge + centerCorrection) * maximumTurnAngle * curveStrength * ramp;

        if (Mathf.Abs(offsetRatio) > 0.65f)
        {
            float returnTurn = -Mathf.Sign(offsetRatio) * Mathf.Lerp(0f, maximumTurnAngle, Mathf.Abs(offsetRatio) * centerReturnBias);
            turn = Mathf.Lerp(turn, returnTurn, 0.85f);
        }
        else if (consecutiveTurnsInDirection >= maxConsecutiveTurnsInOneDirection || Random.value < 0.38f)
        {
            turn = -Mathf.Sign(previousTargetTurn == 0f ? turn : previousTargetTurn) * Mathf.Abs(turn);
        }

        return Mathf.Clamp(turn, minAngle, maxAngle);
    }

    private void TrackTurnDirection(float targetTurn)
    {
        if (Mathf.Abs(targetTurn) < 0.01f)
        {
            return;
        }

        int direction = targetTurn < 0f ? -1 : 1;
        if (direction == preferredTurnDirection)
        {
            consecutiveTurnsInDirection++;
        }
        else
        {
            preferredTurnDirection = direction;
            consecutiveTurnsInDirection = 1;
        }
    }

    private float[] BuildHeightOffsets(float turnAngle)
    {
        int sampleCount = Mathf.Max(2, samplesPerChunk) + 1;
        float[] offsets = new float[sampleCount];
        bool canSpawnHill = nextChunkIndex >= safeStartChunks && turnAngle <= maxHillTurnAngle;
        int hillInterval = Mathf.Max(1, Mathf.RoundToInt(1f / Mathf.Max(0.01f, hillSpawnFrequency)));
        bool scheduledHill = chunksSinceLastHill >= hillInterval;
        bool randomHill = Random.value <= hillSpawnFrequency;
        if (!canSpawnHill || (!scheduledHill && !randomHill))
        {
            chunksSinceLastHill++;
            return offsets;
        }

        chunksSinceLastHill = 0;

        float normalizedHillLength = Mathf.Clamp01(hillLength / Mathf.Max(0.01f, chunkLength));
        float start = Random.Range(0.2f, Mathf.Max(0.21f, 0.8f - normalizedHillLength));
        float end = Mathf.Min(0.9f, start + normalizedHillLength);
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            if (t < start || t > end)
            {
                continue;
            }

            float hillT = Mathf.InverseLerp(start, end, t);
            offsets[i] = Mathf.Sin(hillT * Mathf.PI) * hillHeight;
        }

        return offsets;
    }

    private void SpawnDistanceMarkers(GameObject chunk, Vector3[] centers, float[] heightOffsets, float width)
    {
        if (markerInterval <= 0.01f)
        {
            return;
        }

        int startMarker = Mathf.FloorToInt(GetPathDistanceAtChunkStart() / markerInterval) + 1;
        int endMarker = Mathf.FloorToInt(GetPathDistanceAtChunkEnd() / markerInterval);
        for (int marker = startMarker; marker <= endMarker; marker++)
        {
            float distance = marker * markerInterval;
            float localT = Mathf.InverseLerp(GetPathDistanceAtChunkStart(), GetPathDistanceAtChunkEnd(), distance);
            CreateDistanceMarker(chunk.transform, centers, heightOffsets, width, localT, Mathf.RoundToInt(distance));
        }
    }

    private void CreateDistanceMarker(Transform parent, Vector3[] centers, float[] heightOffsets, float width, float localT, int distance)
    {
        Vector3 center;
        Vector3 forward;
        float heightOffset;
        SampleCenterline(centers, heightOffsets, localT, out center, out forward, out heightOffset);
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        const float edgeHug = 0.12f;
        const float outwardTilt = 14f;
        const float riseLeadDistance = 8f;
        const float riseDepth = 3f;
        const float riseDuration = 0.5f;

        Vector3 outwardDir = right;
        Vector3 signPosition = center + outwardDir * (width * 0.5f + edgeHug) + Vector3.up * (heightOffset + markerHeight);

        GameObject root = new GameObject("Marker_" + distance.ToString() + "m");
        root.transform.SetParent(parent, false);
        root.transform.position = signPosition;
        FaceTowardPlayerOrCamera(root.transform);

        // Lean the sign outward (away from the path centre) for a roadside look.
        Quaternion tiltPlus = Quaternion.AngleAxis(outwardTilt, root.transform.forward);
        Quaternion tiltMinus = Quaternion.AngleAxis(-outwardTilt, root.transform.forward);
        Vector3 upPlus = tiltPlus * root.transform.up;
        Vector3 upMinus = tiltMinus * root.transform.up;
        Quaternion chosenTilt = Vector3.Dot(upPlus, outwardDir) >= Vector3.Dot(upMinus, outwardDir) ? tiltPlus : tiltMinus;
        root.transform.rotation = chosenTilt * root.transform.rotation;

        Material boardMaterial = GetSignBoardMaterial();

        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "Post";
        post.transform.SetParent(root.transform, false);
        post.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        post.transform.localRotation = Quaternion.identity;
        post.transform.localScale = new Vector3(0.06f, 0.45f, 0.06f);
        MeshRenderer postRenderer = post.GetComponent<MeshRenderer>();
        if (postRenderer != null) postRenderer.sharedMaterial = boardMaterial;

        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Board";
        board.transform.SetParent(root.transform, false);
        board.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        board.transform.localRotation = Quaternion.identity;
        board.transform.localScale = new Vector3(1.2f, 0.7f, 0.08f);
        MeshRenderer boardRenderer = board.GetComponent<MeshRenderer>();
        if (boardRenderer != null) boardRenderer.sharedMaterial = boardMaterial;

        GameObject label = new GameObject("Text");
        label.transform.SetParent(root.transform, false);
        label.transform.localPosition = new Vector3(0f, 0.2f, 0.06f);
        // Flip 180 so the text reads correctly for the player rolling toward it (un-mirror).
        label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMeshPro text = label.AddComponent<TextMeshPro>();
        text.text = distance.ToString() + "m";
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.black;
        text.enableAutoSizing = true;
        text.fontSizeMin = 1f;
        text.fontSizeMax = 8f;
        text.rectTransform.sizeDelta = new Vector2(1.15f, 0.65f);

        DistanceMarkerRiser riser = root.AddComponent<DistanceMarkerRiser>();
        riser.Initialize(player, signPosition, riseLeadDistance, riseDepth, riseDuration);
    }

    private void SpawnObstacles(GameObject chunk, Vector3[] centers, float[] heightOffsets, float width, float turnAngle)
    {
        if (nextChunkIndex < obstacleSafeStartChunks || obstacleSpawnChance <= 0f || obstacleCountPerChunk <= 0)
        {
            return;
        }

        // Difficulty ramps with distance: more frequent obstacles, and more per chunk over time.
        float pathDistance = GetPathDistanceAtChunkStart();
        float level = Mathf.Floor(pathDistance / 100f);
        float currentSpawnChance = Mathf.Min(maxObstacleSpawnChance, obstacleSpawnChance + level * obstacleChancePer100m);
        int currentMaxCount = obstacleCountPerChunk + Mathf.FloorToInt(pathDistance / Mathf.Max(50f, obstacleCountStepMeters));

        if (Random.value > currentSpawnChance)
        {
            return;
        }

        int count = Random.Range(1, currentMaxCount + 1);
        for (int i = 0; i < count; i++)
        {
            float localT = Random.Range(0.18f, 0.82f);
            float heightOffset = SampleHeightOffset(heightOffsets, localT);
            if (heightOffset > obstacleHillAvoidHeight)
            {
                continue;
            }

            Vector3 center;
            Vector3 forward;
            SampleCenterline(centers, heightOffsets, localT, out center, out forward, out heightOffset);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            // 장애물마다 랜덤 배율 (길에 비해 충분히 크게)
            float obScale = Random.Range(obstacleScaleMin, obstacleScaleMax);
            Vector3 scaledSize = obstacleSize * obScale;
            float halfSafeWidth = Mathf.Max(0.25f, width * 0.5f - obstacleLanePadding);
            float lateral = Random.Range(-halfSafeWidth, halfSafeWidth);
            if (Mathf.Abs(lateral) < scaledSize.x)
            {
                lateral = Mathf.Sign(Random.value - 0.5f) * scaledSize.x;
            }

            Vector3 position = center + right * lateral + Vector3.up * (heightOffset + scaledSize.y * 0.5f);
            GameObject obstacle = InstantiateObstacle(chunk.transform);
            obstacle.name = "Obstacle";
            obstacle.transform.position = position;
            obstacle.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            obstacle.transform.localScale = scaledSize;

            ObstacleHitFeedback feedback = obstacle.GetComponent<ObstacleHitFeedback>();
            if (feedback == null)
            {
                feedback = obstacle.AddComponent<ObstacleHitFeedback>();
            }
            feedback.SetHaptics(haptics);
            feedback.SetGameManager(gameManager);
        }
    }

    private GameObject InstantiateObstacle(Transform parent)
    {
        GameObject prefab = ChooseObstaclePrefab();
        GameObject obstacle;
        if (prefab != null)
        {
            obstacle = Instantiate(prefab, parent);
            obstacle.SetActive(true);
            return obstacle;
        }

        obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.transform.SetParent(parent, false);
        return obstacle;
    }

    private GameObject ChooseObstaclePrefab()
    {
        int choice = Random.Range(0, 3);
        if (choice == 0 && boxObstaclePrefab != null) return boxObstaclePrefab;
        if (choice == 1 && cylinderObstaclePrefab != null) return cylinderObstaclePrefab;
        if (choice == 2 && coneObstaclePrefab != null) return coneObstaclePrefab;
        if (boxObstaclePrefab != null) return boxObstaclePrefab;
        if (cylinderObstaclePrefab != null) return cylinderObstaclePrefab;
        return coneObstaclePrefab;
    }

    private float GetPathDistanceAtChunkStart()
    {
        return nextChunkIndex * chunkLength;
    }

    private float GetPathDistanceAtChunkEnd()
    {
        return (nextChunkIndex + 1) * chunkLength;
    }

    private Vector3[] BuildCurveCenters(Vector3 startPosition, Vector3 startForward, Vector3 endForward)
    {
        int sampleCount = Mathf.Max(2, samplesPerChunk) + 1;
        Vector3[] centers = new Vector3[sampleCount];
        centers[0] = startPosition;

        float stepLength = chunkLength / (sampleCount - 1);
        Vector3 previous = startPosition;
        for (int i = 1; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            Vector3 forward = Vector3.Slerp(startForward, endForward, smoothT).normalized;
            previous += forward * stepLength;
            previous.y = pathY;
            centers[i] = previous;
        }

        return centers;
    }

    private void SampleCenterline(Vector3[] centers, float[] heightOffsets, float localT, out Vector3 center, out Vector3 forward, out float heightOffset)
    {
        float scaled = Mathf.Clamp01(localT) * (centers.Length - 1);
        int index = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, centers.Length - 2);
        float t = scaled - index;
        center = Vector3.Lerp(centers[index], centers[index + 1], t);
        forward = (centers[index + 1] - centers[index]).normalized;
        heightOffset = Mathf.Lerp(GetHeightOffset(heightOffsets, index), GetHeightOffset(heightOffsets, index + 1), t);
    }

    private float SampleHeightOffset(float[] heightOffsets, float localT)
    {
        if (heightOffsets == null || heightOffsets.Length == 0)
        {
            return 0f;
        }

        float scaled = Mathf.Clamp01(localT) * (heightOffsets.Length - 1);
        int index = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, heightOffsets.Length - 1);
        int next = Mathf.Clamp(index + 1, 0, heightOffsets.Length - 1);
        return Mathf.Lerp(heightOffsets[index], heightOffsets[next], scaled - index);
    }

    private float GetHeightOffset(float[] heightOffsets, int index)
    {
        if (heightOffsets == null || index < 0 || index >= heightOffsets.Length)
        {
            return 0f;
        }

        return heightOffsets[index];
    }

    private void FaceTowardPlayerOrCamera(Transform target)
    {
        Transform lookTarget = player != null ? player : Camera.main != null ? Camera.main.transform : null;
        if (lookTarget == null)
        {
            return;
        }

        Vector3 direction = lookTarget.position - target.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        target.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    private Material GetSignBoardMaterial()
    {
        if (signBoardMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            signBoardMaterial = new Material(shader);
            signBoardMaterial.color = Color.white;
            if (signBoardMaterial.HasProperty("_BaseColor")) signBoardMaterial.SetColor("_BaseColor", Color.white);
        }

        return signBoardMaterial;
    }


    private Mesh BuildPathMesh(Vector3[] centers, float[] heightOffsets, float width)
    {
        float halfWidth = width * 0.5f;
        float bottomY = pathY - Mathf.Max(0.05f, pathThickness);
        int count = centers.Length;
        Vector3[] vertices = new Vector3[count * 4];
        Vector2[] uvs = new Vector2[vertices.Length];

        for (int i = 0; i < count; i++)
        {
            Vector3 forward = GetForwardAt(centers, i);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            float heightOffset = heightOffsets != null && i < heightOffsets.Length ? heightOffsets[i] : 0f;
            Vector3 elevatedCenter = centers[i] + Vector3.up * heightOffset;
            Vector3 topLeft = elevatedCenter - right * halfWidth;
            Vector3 topRight = elevatedCenter + right * halfWidth;
            Vector3 bottomLeft = new Vector3(topLeft.x, bottomY, topLeft.z);
            Vector3 bottomRight = new Vector3(topRight.x, bottomY, topRight.z);
            int baseIndex = i * 4;

            vertices[baseIndex] = topLeft;
            vertices[baseIndex + 1] = topRight;
            vertices[baseIndex + 2] = bottomLeft;
            vertices[baseIndex + 3] = bottomRight;

            float v = i / (float)(count - 1);
            uvs[baseIndex] = new Vector2(0f, v);
            uvs[baseIndex + 1] = new Vector2(1f, v);
            uvs[baseIndex + 2] = new Vector2(0f, v);
            uvs[baseIndex + 3] = new Vector2(1f, v);
        }

        List<int> triangles = new List<int>();
        for (int i = 0; i < count - 1; i++)
        {
            int a = i * 4;
            int b = (i + 1) * 4;

            AddQuad(triangles, a, b, b + 1, a + 1);
            AddQuad(triangles, a + 1, b + 1, b + 3, a + 3);
            AddQuad(triangles, b, a, a + 2, b + 2);
            AddQuad(triangles, a + 2, a + 3, b + 3, b + 2);
        }

        AddQuad(triangles, 0, 1, 3, 2);
        int last = (count - 1) * 4;
        AddQuad(triangles, last + 1, last, last + 2, last + 3);

        Mesh mesh = new Mesh();
        mesh.name = "Generated_Path_Chunk";
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private Vector3 GetForwardAt(Vector3[] centers, int index)
    {
        if (index == 0)
        {
            return (centers[1] - centers[0]).normalized;
        }

        if (index == centers.Length - 1)
        {
            return (centers[index] - centers[index - 1]).normalized;
        }

        return (centers[index + 1] - centers[index - 1]).normalized;
    }

    private void AddQuad(List<int> triangles, int a, int b, int c, int d)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
        triangles.Add(a);
        triangles.Add(c);
        triangles.Add(d);
    }

    private void DestroyChunk(GameObject chunk)
    {
        if (chunk == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            chunk.transform.SetParent(null);
            chunk.SetActive(false);
            Destroy(chunk);
        }
        else
        {
            DestroyImmediate(chunk);
        }
    }

    private void OnDrawGizmos()
    {
        if (!showCenterlineGizmos)
        {
            return;
        }

        Gizmos.color = centerlineGizmoColor;
        foreach (Vector3[] centers in chunkCenterlines)
        {
            if (centers == null || centers.Length < 2)
            {
                continue;
            }

            for (int i = 0; i < centers.Length - 1; i++)
            {
                Vector3 start = centers[i] + Vector3.up * 0.08f;
                Vector3 end = centers[i + 1] + Vector3.up * 0.08f;
                Gizmos.DrawLine(start, end);
            }
        }

        if (chunkCenterlines.Count > 0)
        {
            return;
        }

        Transform parent = chunkParent != null ? chunkParent : transform;
        for (int i = 0; i < parent.childCount; i++)
        {
            MeshFilter meshFilter = parent.GetChild(i).GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null)
            {
                continue;
            }

            Vector3[] vertices = meshFilter.sharedMesh.vertices;
            int sampleCount = vertices.Length / 4;
            for (int sample = 0; sample < sampleCount - 1; sample++)
            {
                int current = sample * 4;
                int next = (sample + 1) * 4;
                Vector3 start = (vertices[current] + vertices[current + 1]) * 0.5f + Vector3.up * 0.08f;
                Vector3 end = (vertices[next] + vertices[next + 1]) * 0.5f + Vector3.up * 0.08f;
                Gizmos.DrawLine(start, end);
            }
        }
    }

    private void OnValidate()
    {
        minimumSafeWidth = Mathf.Max(1.5f, minimumSafeWidth);
        pathWidth = Mathf.Max(pathWidth, minimumSafeWidth);
        curveAngleRange.x = Mathf.Clamp(curveAngleRange.x, -25f, 25f);
        curveAngleRange.y = Mathf.Clamp(curveAngleRange.y, -25f, 25f);
        curveStrength = Mathf.Clamp(curveStrength, 0.1f, 2f);
        maximumTurnAngle = Mathf.Clamp(maximumTurnAngle, 4f, 25f);
        curveSmoothness = Mathf.Clamp01(curveSmoothness);
        maximumLateralOffset = Mathf.Max(2f, maximumLateralOffset);
        centerReturnBias = Mathf.Clamp01(centerReturnBias);
        curvePeriodInChunks = Mathf.Clamp(curvePeriodInChunks, 3f, 12f);
        curveRandomness = Mathf.Clamp01(curveRandomness);
        maxConsecutiveTurnsInOneDirection = Mathf.Clamp(maxConsecutiveTurnsInOneDirection, 1, 4);
        easyStartChunks = Mathf.Max(0, easyStartChunks);
        startingCurveMultiplier = Mathf.Clamp01(startingCurveMultiplier);
        samplesPerChunk = Mathf.Clamp(samplesPerChunk, 4, 24);
        chunkLength = Mathf.Max(4f, chunkLength);
        pathThickness = Mathf.Max(0.05f, pathThickness);
        hillSpawnFrequency = Mathf.Clamp01(hillSpawnFrequency);
        hillHeight = Mathf.Clamp(hillHeight, 0f, 2.5f);
        hillLength = Mathf.Clamp(hillLength, 1.5f, chunkLength * 0.8f);
        safeStartChunks = Mathf.Max(0, safeStartChunks);
        maxHillTurnAngle = Mathf.Clamp(maxHillTurnAngle, 1f, maximumTurnAngle);
        markerInterval = Mathf.Max(1f, markerInterval);
        markerSideOffset = Mathf.Max(0.2f, markerSideOffset);
        markerHeight = Mathf.Max(0.4f, markerHeight);
        obstacleSpawnChance = Mathf.Clamp01(obstacleSpawnChance);
        obstacleSize = new Vector3(Mathf.Max(0.2f, obstacleSize.x), Mathf.Max(0.2f, obstacleSize.y), Mathf.Max(0.2f, obstacleSize.z));
        obstacleCountPerChunk = Mathf.Clamp(obstacleCountPerChunk, 0, 4);
        obstacleSafeStartChunks = Mathf.Max(0, obstacleSafeStartChunks);
        obstacleLanePadding = Mathf.Max(0.2f, obstacleLanePadding);
        obstacleHillAvoidHeight = Mathf.Max(0f, obstacleHillAvoidHeight);
    }
}
