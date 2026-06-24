// 씬 간에 유지되는 전역 게임 데이터 (static이라 LoadScene 후에도 값 유지)
public static class GameData
{
    public static string playerName = "";

    // 햄틱 모드 선택 결과
    public static bool hapticEnabled = true;   // false면 게임 중 햄틱(시리얼+럼블) 전부 끕
    public static string hapticPort = "";      // 선택한 COM 포트
}

