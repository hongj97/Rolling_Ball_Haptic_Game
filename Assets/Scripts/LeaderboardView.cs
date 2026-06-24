using UnityEngine;
using UnityEngine.UI;

// 리더보드 표시: 컨테이너 안에 헤더 + 기록 행을 코드로 생성.
// 행: [순위] [이름] [DIST] [SCORE]. 방금 세운 기록은 강조색.
public class LeaderboardView : MonoBehaviour
{
    [SerializeField] private RectTransform container;
    [SerializeField] private Font font;
    [SerializeField] private int fontSize = 22;
    [SerializeField] private float rowHeight = 34f;
    [SerializeField] private Color headerColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color normalColor = new Color(0.92f, 0.92f, 0.92f);
    [SerializeField] private Color highlightColor = new Color(1f, 0.95f, 0.35f);

    public void Refresh(int highlightIndex)
    {
        if (container == null) return;
        for (int i = container.childCount - 1; i >= 0; i--)
            Destroy(container.GetChild(i).gameObject);

        AddRow("#", "NAME", "DIST", "SCORE", headerColor, FontStyle.Bold);

        var list = Leaderboard.Load();
        for (int i = 0; i < list.Count && i < Leaderboard.MaxEntries; i++)
        {
            var e = list[i];
            bool hi = (i == highlightIndex);
            AddRow((i + 1).ToString(), e.name, e.distance + "m", e.score.ToString(),
                   hi ? highlightColor : normalColor, hi ? FontStyle.Bold : FontStyle.Normal);
        }
    }

    public void ClearRecords()
    {
        Leaderboard.Clear();
        Refresh(-1);
    }

    void AddRow(string rank, string name, string dist, string score, Color color, FontStyle style)
    {
        var row = new GameObject("Row", typeof(RectTransform));
        row.transform.SetParent(container, false);
        var le = row.AddComponent<LayoutElement>();
        le.preferredHeight = rowHeight;
        le.minHeight = rowHeight;

        MakeCol(row.transform, rank, 0.00f, 0.13f, TextAnchor.MiddleCenter, color, style);
        MakeCol(row.transform, name, 0.15f, 0.58f, TextAnchor.MiddleLeft, color, style);
        MakeCol(row.transform, dist, 0.58f, 0.78f, TextAnchor.MiddleRight, color, style);
        MakeCol(row.transform, score, 0.78f, 1.00f, TextAnchor.MiddleRight, color, style);
    }

    void MakeCol(Transform parent, string text, float xMin, float xMax, TextAnchor anchor, Color color, FontStyle style)
    {
        var go = new GameObject("Col", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(xMin, 0f);
        rt.anchorMax = new Vector2(xMax, 1f);
        rt.offsetMin = new Vector2(4f, 0f);
        rt.offsetMax = new Vector2(-4f, 0f);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.alignment = anchor;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Truncate;
    }
}
