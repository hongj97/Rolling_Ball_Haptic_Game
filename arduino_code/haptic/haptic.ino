/*
  haptic_monitor.ino  —  Phase 2 최종 (Unity 연동 대응)
  시리얼로 "P<0-100> G<0-100> V<0-100>\n"을 받아 팬텀 햅틱 출력.
  보내는 쪽이 Python이든 Unity든 동일하게 작동.

  하드웨어:  Arduino Nano + TCA9548A(0x70) + Crowtail Haptic Motor v2.0 x2
  배선:      Nano A4(SDA)/A5(SCL) -> TCA9548A SDA/SCL
             TCA9548A 채널1(SD1/SC1) -> 왼쪽 모터
             TCA9548A 채널2(SD2/SC2) -> 오른쪽 모터
             모터 VCC/GND -> 5V/GND
  라이브러리: Adafruit DRV2605
  통신:      115200 baud

  P = 좌우 위치 -> 팬텀 위치
  V = 속도/세기 -> 전체 진동 세기 (GATE_V 미만이면 무음)
  G = 그리퍼   -> 현재 미사용(수신만)

  연결 테스트: 시리얼 모니터(115200)에서 "P50 G50 V100" 입력 시 양쪽 진동.
*/

#include <Wire.h>
#include <Adafruit_DRV2605.h>

#define TCAADDR 0x70

const uint8_t CH_LEFT  = 1;            // 왼쪽 모터: SD1/SC1
const uint8_t CH_RIGHT = 2;            // 오른쪽 모터: SD2/SC2

const uint8_t MAX_TOTAL    = 200;      // 최대 속도일 때 전체 세기 (0~255)
const uint8_t TOTAL_ON_MIN = 120;      // 켜질 때 최소 전체 세기 (저속 대비 확보)
const uint8_t GATE_V       = 25;       // 이 속도 미만이면 무음
const uint8_t MIN_DRIVE    = 50;       // ERM이 확실히 도는 최소 진폭

const float POS_CONTRAST = 1.0;        // 위치 확장 (1.0=그대로)
const float CUT_W        = 0.06;       // 끝 6% 구간에서 반대쪽 모터 OFF
const float GAMMA        = 0.6;        // 가중 지수: 0.5=sqrt, 1.0=선형

const unsigned long TIMEOUT_MS = 500;  // 데이터 끊기면 모터 정지(안전)

Adafruit_DRV2605 drv;

char buf[32];
uint8_t idx = 0;
unsigned long lastPacket = 0;
unsigned long lastRefresh = 0;

void tcaselect(uint8_t ch) {
  if (ch > 7) return;
  Wire.beginTransmission(TCAADDR);
  Wire.write(1 << ch);
  Wire.endTransmission();
  delay(2);
}

bool initMotor(uint8_t ch) {
  tcaselect(ch);
  if (!drv.begin()) {
    Serial.print("DRV2605 not found on channel ");
    Serial.println(ch);
    return false;
  }
  drv.selectLibrary(1);
  drv.useERM();
  drv.setMode(DRV2605_MODE_REALTIME);   // 실시간 진폭(RTP) 모드
  Serial.print("Motor ready on channel ");
  Serial.println(ch);
  return true;
}

void setAmp(uint8_t ch, uint8_t amp) {
  tcaselect(ch);
  drv.setRealtimeValue(amp);
}

void allOff() {
  setAmp(CH_LEFT, 0);
  setAmp(CH_RIGHT, 0);
}

// 약한 진폭을 자르지 않고 MIN_DRIVE~total 구간으로 재매핑
uint8_t shape(float amp, float total) {
  if (amp < 2.0 || total <= MIN_DRIVE) return 0;
  return (uint8_t)(MIN_DRIVE + (amp / total) * (total - MIN_DRIVE));
}

// pan(0~100)을 두 모터 사이 팬텀 위치로 (감마 가중)
void phantom(uint8_t pan, uint8_t total) {
  float pos = pan / 100.0;
  pos = 0.5 + (pos - 0.5) * POS_CONTRAST;
  if (pos < 0.0) pos = 0.0;
  if (pos > 1.0) pos = 1.0;

  float lw = pow(1.0 - pos, GAMMA);
  float rw = pow(pos, GAMMA);

  uint8_t l = ((1.0 - pos) < CUT_W) ? 0 : shape(total * lw, total);
  uint8_t r = (pos < CUT_W)         ? 0 : shape(total * rw, total);

  setAmp(CH_LEFT,  l);
  setAmp(CH_RIGHT, r);
}

void setup() {
  Serial.begin(115200);
  Wire.begin();   // Nano: SDA=A4, SCL=A5

  Serial.println("haptic_monitor: ready (P G V over serial @115200)");

  bool leftOK  = initMotor(CH_LEFT);
  bool rightOK = initMotor(CH_RIGHT);

  if (!leftOK && !rightOK) {
    Serial.println("No motors found. Check wiring.");
    while (1);
  }
  if (!leftOK)  Serial.println("WARNING: left motor missing");
  if (!rightOK) Serial.println("WARNING: right motor missing");

  allOff();
  Serial.println("Waiting for serial data: P<0-100> G<0-100> V<0-100>");
}

void loop() {
  // 시리얼에서 한 줄(개행까지) 읽어 파싱
  while (Serial.available()) {
    char c = Serial.read();
    if (c == '\n') {
      buf[idx] = '\0';

      int left, right;
      int p, g, v;

      // 방식 B: "L<0-255> R<0-255>" 직접 제어 (Unity가 좌우 세기 계산)
      if (sscanf(buf, "L%d R%d", &left, &right) == 2) {
        left  = constrain(left, 0, 255);
        right = constrain(right, 0, 255);
        setAmp(CH_LEFT,  left);
        setAmp(CH_RIGHT, right);
        lastPacket = millis();
      }
      // 기존 "P G V" 형식 호환 (시리얼 모니터 수동 테스트용)
      else if (sscanf(buf, "P%d G%d V%d", &p, &g, &v) == 3) {
        p = constrain(p, 0, 100);
        v = constrain(v, 0, 100);
        if (v < GATE_V) {
          allOff();
        } else {
          uint8_t total = map(v, GATE_V, 100, TOTAL_ON_MIN, MAX_TOTAL);
          phantom((uint8_t)p, total);
        }
        lastPacket = millis();
      }

      idx = 0;
    } else if (idx < sizeof(buf) - 1) {
      buf[idx++] = c;
    }
  }

  // 안전장치: 데이터 끊기면 정지
  if (lastPacket != 0 && millis() - lastPacket > TIMEOUT_MS) {
    allOff();
    lastPacket = 0;
  }

  // 자동 복구: 칩 리셋돼도 2초마다 RTP 모드 재설정
  if (millis() - lastRefresh > 2000) {
    lastRefresh = millis();
    tcaselect(CH_LEFT);  drv.setMode(DRV2605_MODE_REALTIME);
    tcaselect(CH_RIGHT); drv.setMode(DRV2605_MODE_REALTIME);
  }
}