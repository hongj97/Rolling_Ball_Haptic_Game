# Rolling Ball Haptic Game

커스텀 시리얼 햅틱 장치와 연동되는 3D 엔드리스 러너 게임.
공을 굴려 장애물을 피하며 달리고, 좌우 진동 햅틱으로 길의 위치 감각을 전달합니다.

*A 3D endless-runner that integrates a custom serial haptic device. Roll the ball, dodge obstacles, and feel the track position through left/right vibration haptics.*

> **Unity 6000.3.12f1** · URP · New Input System

![Gameplay](images/04_gameplay.png)

---

## 주요 기능 / Features

- **오프닝 화면 / Opening** — 플레이어 이름 입력(영문) + 모드 선택(HAPTIC / NO HAPTIC)
  *Name input (English) and mode select (HAPTIC / NO HAPTIC).*
- **햅틱 연결 / Haptic connect** — COM 포트 자동 탐지(DETECT & CONNECT) 또는 수동 선택. 펌웨어 부팅 시그니처 핸드셰이크로 *실제 장치가 응답할 때만* 연결.
  *Auto-detect & connect (or manual). A firmware boot-signature handshake means it reports "Connected" only when a real device responds.*
- **엔드리스 러너 / Endless runner** — 절차적 경로, 장애물, 언덕, 거리 표지판, 점증 난이도.
  *Procedural path, obstacles, hills, distance markers, ramping difficulty.*
- **카운트다운 재시작 / Countdown restart** — 떨어져 죽으면 원점에서 3·2·1·GO 후 재시작(Enter 또는 버튼).
  *On falling, restart from the origin after a 3·2·1·GO countdown (Enter or button).*
- **리더보드 / Leaderboard** — 이름 · Distance · Score 로컬 영구 저장(상위 7), 순위 표시, 기록 초기화.
  *Local persistent leaderboard (top 7) with name, distance, score; clearable.*
- **게임오버 / Game over** — 재시작 / Home(오프닝으로) / 기록 초기화.
  *Restart / Home / Clear Records.*

---

## 요구사항 / Requirements

| 구분 / Item | 내용 / Detail |
|------|------|
| 엔진 / Engine | Unity **6000.3.12f1** (URP, New Input System) |
| 햅틱(선택) / Haptics (optional) | Arduino Nano + TCA9548A(0x70) + Crowtail Haptic Motor v2.0 ×2 (DRV2605) |
| 라이브러리 / Library | Adafruit DRV2605 (Arduino) |
| 통신 / Comms | Serial **115200** baud |

> 햅틱 장치가 없어도 **NO HAPTIC** 모드로 플레이할 수 있습니다.
> *You can still play in **NO HAPTIC** mode without the device.*

---

## 실행 방법 / Getting started

1. 저장소를 클론하고 Unity Hub에서 프로젝트를 엽니다.
   *Clone the repo and open the project in Unity Hub.*
2. `Assets/Scenes/OpeningScene.unity` 를 열고 재생합니다. (빌드 시 첫 씬)
   *Open `Assets/Scenes/OpeningScene.unity` and press Play (it is the first build scene).*
3. 이름을 입력하고 모드를 선택합니다. / *Enter a name and pick a mode.*
   - **HAPTIC**: 아두이노를 USB로 연결 후 **DETECT & CONNECT** 로 자동 검색하거나 드롭다운에서 직접 골라 **CONNECT**.
     *Plug in the Arduino, then **DETECT & CONNECT** (auto) or pick a port and **CONNECT**.*
   - **NO HAPTIC**: 바로 게임 시작. / *Start immediately.*

|  |  |
|---|---|
| ![Opening](images/01_opening.png) | ![Mode select](images/02_mode_select.png) |
| 이름 입력 / Name input | 모드 선택 / Mode select |
| ![Connect](images/03_connect_device.png) | ![Game over](images/05_gameover_leaderboard.png) |
| 햅틱 연결 / Haptic connect | 리더보드 / Leaderboard |

---

## 햅틱 하드웨어 / Haptic hardware

펌웨어 / Firmware: [`arduino_code/haptic/haptic.ino`](arduino_code/haptic/haptic.ino)

- 배선 / Wiring: Nano A4(SDA)/A5(SCL) → TCA9548A → 채널1=왼쪽 모터, 채널2=오른쪽 모터, 모터 VCC/GND → 5V/GND.
- 시리얼 명령 / Serial commands:
  - `L<0-255> R<0-255>\n` — 좌우 모터 세기 직접 제어(게임이 사용). *Direct left/right motor amplitude (used by the game).*
  - `P<0-100> G<0-100> V<0-100>\n` — 팬텀 위치/세기(수동 테스트용). *Phantom position/intensity (manual testing).*
- 부팅 시 `haptic_monitor: ready ...` 를 출력하며, 게임은 이 시그니처로 장치를 식별합니다.
  *On boot it prints `haptic_monitor: ready ...`; the game identifies the device by this signature.*

---

## 조작 / Controls

- **A / D** 또는 **← / →** — 좌우 이동 / move left-right
- **Enter** — 시작 / 게임오버 후 재시작 / start, or restart after game over
- 마우스 / Mouse — 버튼 클릭(Connect, Detect, Home, Clear Records)

---

## 폴더 구조 / Project layout

```
Assets/
  Scenes/        OpeningScene, RollingBallPrototype
  Scripts/       게임 로직 / game logic
arduino_code/
  haptic/haptic.ino   햅틱 펌웨어 / haptic firmware
images/          README 스크린샷 / README screenshots
Packages/        패키지 매니페스트 / package manifest
ProjectSettings/ 프로젝트 설정 / project settings
```

### 주요 스크립트 / Key scripts

- `EndlessRunnerGameManager` — 게임 진행·카운트다운·게임오버·재시작·Home / game flow, countdown, game over, restart, home
- `PathChunkSpawner` — 절차적 경로·장애물·표지판 생성 / procedural path, obstacles, markers
- `RollingRockController` — 공 물리 이동 / ball physics movement
- `HapticConnection` (+ `HapticSerial`) — 시리얼 연결(싱글턴, 핸드셰이크/자동탐지) / serial connection (singleton, handshake/auto-detect)
- `OpeningFlow` — 오프닝 화면 흐름(이름/모드/연결) / opening flow (name/mode/connect)
- `Leaderboard` / `LeaderboardView` — 로컬 영구 리더보드 / local persistent leaderboard


---

## 개발 노트 / Development note

이 프로젝트는 개발 과정에서 **MCP(Model Context Protocol)** 를 활용해 AI 어시스턴트(Claude)가 Unity 에디터를 직접 조작하며 제작되었습니다. 씬 구성, 스크립트 작성·수정, UI 배치, 햅틱 연동 등을 MCP 브리지([MCP for Unity](https://github.com/CoplayDev/unity-mcp))를 통해 진행했습니다.

*This project was built with the help of **MCP (Model Context Protocol)**: an AI assistant (Claude) drove the Unity Editor directly — scene setup, script authoring/editing, UI layout, and haptic integration — through the [MCP for Unity](https://github.com/CoplayDev/unity-mcp) bridge.*
