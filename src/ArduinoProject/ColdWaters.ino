// Install lib TM1638 - https://github.com/dvarrel/TM1638

#include <Arduino.h>
#include <TM1638.h>

//choose digital pins compatibles with your board
#define STB 2  // Strobe digital pin
#define CLK 3  // clock digital pin
#define DIO 4  // data digital pin

#define PARAM_DELIMITER ','

#define ERR_CODE_GENERAL 101
#define ERR_CODE_INVALID_PARAM 102
#define ERR_CODE_INVALID_MSG_FORMAT 103
#define ERR_CODE_INVALID_COMMAND 104
#define ERR_CODE_INVALID_CHECKSUM 105

TM1638 tm(CLK, DIO, STB);
String inBuffer = "";
uint8_t lastBtns = 0;

void setup() {
  Serial.begin(19200);
  tm.reset();

  tm.displayTurnOn();
  tm.displayClear();
  tm.displaySetBrightness(PULSE4_16);

  sendCommand("STR,1");
  delay(500);
  sendCommand("STR,2");
}

void loop() {
  if (Serial.available()) {
    int inByte = Serial.read();
    inBuffer += (char)inByte;

    if (inByte == '\n') {
      processCommand(inBuffer);
      inBuffer = "";
    }

    if (inBuffer.length() > 128) {
      inBuffer = "";
    }
  }

  uint8_t buttons = tm.getButtons();

  if (buttons != lastBtns) {
    uint8_t diff = buttons ^ lastBtns;
    for (uint8_t i = 0; i < 8; i++) {
      if (diff & (1 << i)) {
        sendCommand("BCE," + String(i) + "," + String((buttons >> i) & 1));
      }
    }

    lastBtns = buttons;
  }
}

inline void SendErrorCode(uint8_t errNo) {
  sendCommand("SER," + String(errNo));
}

void processCommand(String &cmd) {
  const size_t length = cmd.length();

  // Format: CMD[,param]*XX\n
  if (length < 7 || cmd[length - 1] != '\n')
  {
    return;
  }

  size_t end = length - 1;

  // Optional CR before LF.
  if (end > 0 && cmd[end - 1] == '\r'){
    --end;
  }

  if (end < 6 || cmd[end - 3] != '*'){
    return;
  }

  const size_t star = end - 3;

  // Parse hexadecimal checksum.
  uint8_t expectedChecksum = 0;

  for (size_t i = star + 1; i < end; ++i) {
    char c = cmd[i];
    uint8_t digit;

    if (c >= '0' && c <= '9'){
      digit = c - '0';
    }
    else if (c >= 'A' && c <= 'F'){
      digit = c - 'A' + 10;
    }
    else if (c >= 'a' && c <= 'f'){
      digit = c - 'a' + 10;
    }
    else{
      return;
    }

    expectedChecksum = (expectedChecksum << 4) | digit;
  }

  uint8_t checksum = 0;
  for (size_t i = 0; i < star; ++i){
    checksum ^= (uint8_t)cmd[i];
  }

  if (checksum != expectedChecksum) {
    SendErrorCode(ERR_CODE_INVALID_CHECKSUM);
    return;
  }

  // Validate command name.
  for (size_t i = 0; i < 3; ++i) {
    if (cmd[i] < 'A' || cmd[i] > 'Z'){
      return;
    }
  }

  // Parse decimal parameters.
  uint16_t params[8];
  uint8_t paramCount = 0;
  size_t pos = 3;

  while (pos < star) {
    if (cmd[pos++] != PARAM_DELIMITER) {
      SendErrorCode(ERR_CODE_INVALID_MSG_FORMAT);
      return;
    }

    if (paramCount >= 8 || pos >= star) {
      SendErrorCode(ERR_CODE_INVALID_MSG_FORMAT);
      return;
    }

    uint32_t value = 0;
    bool hasDigit = false;

    while (pos < star && cmd[pos] != PARAM_DELIMITER) {
      char c = cmd[pos++];

      if (c < '0' || c > '9') {
        SendErrorCode(ERR_CODE_INVALID_MSG_FORMAT);
        return;
      }

      hasDigit = true;

      // Check overflow before multiplication.
      uint8_t digit = c - '0';

      if (value > (65535UL - digit) / 10) {
        SendErrorCode(ERR_CODE_INVALID_MSG_FORMAT);
        return;
      }

      value = value * 10 + digit;
    }

    if (!hasDigit) {
      SendErrorCode(ERR_CODE_INVALID_MSG_FORMAT);
      return;
    }

    params[paramCount++] = (uint16_t)value;
  }

  // Process commands.
  if (cmd.startsWith("SLS")) {
    SetLedState(paramCount, params);
  } else if (cmd.startsWith("SDB")) {
    SetDisplayBrightness(paramCount, params);
  } else if (cmd.startsWith("SDV")) {
    SetDisplayValue(paramCount, params);
  } else if (cmd.startsWith("CLS")) {
    ClearState(paramCount, params);
  } else {
    SendErrorCode(ERR_CODE_INVALID_COMMAND);
  }
}

void ClearState(uint8_t paramCount, uint16_t *params) {
  if (paramCount != 0) {
    SendErrorCode(ERR_CODE_INVALID_PARAM);
    return;
  }
 
  tm.writeLeds(0);
  tm.displayClear();
}

// SLS.<led>.<state>
void SetLedState(uint8_t paramCount, uint16_t *params) {
  if (paramCount != 2) {
    SendErrorCode(ERR_CODE_INVALID_PARAM);
    return;
  }

  uint16_t led = params[0];
  uint16_t state = params[1];

  if (state > 1) {
    SendErrorCode(ERR_CODE_INVALID_PARAM);
    return;
  }

  tm.writeLed(led, state == 1 ? ON : OFF);
}

// SDB.<brightness>
void SetDisplayBrightness(uint8_t paramCount, uint16_t *params) {
  if (paramCount != 1) {
    SendErrorCode(ERR_CODE_INVALID_PARAM);
    return;
  }

  uint16_t brightness = params[0];

  pulse_t brightnessValue = PULSE1_16;
  switch (brightness) {
    case 1:
      brightnessValue = PULSE1_16;
      break;
    case 2:
      brightnessValue = PULSE2_16;
      break;
    case 3:
      brightnessValue = PULSE4_16;
      break;
    case 4:
      brightnessValue = PULSE10_16;
      break;
    case 5:
      brightnessValue = PULSE10_16;
      break;
    case 6:
      brightnessValue = PULSE11_16;
      break;
    case 7:
      brightnessValue = PULSE12_16;
      break;
    case 8:
      brightnessValue = PULSE13_16;
      break;
    case 9:
      brightnessValue = PULSE14_16;
      break;
    default:
      SendErrorCode(ERR_CODE_INVALID_PARAM);
      return;
  }

  tm.displaySetBrightness(brightnessValue);
}

void SetDisplayValue(uint8_t paramCount, uint16_t *params) {
  if (paramCount != 3 && paramCount != 4) {
    SendErrorCode(ERR_CODE_INVALID_PARAM);
    return;
  }

  const uint16_t display = params[0];
  const uint16_t negative = params[1];
  const uint16_t integerPart = params[2];
  const bool hasFraction = paramCount == 4;
  const uint16_t fraction = hasFraction ? params[3] : 0;

  if (display > 1 || negative > 1 || (hasFraction && fraction > 9)) {
    SendErrorCode(ERR_CODE_INVALID_PARAM);
    return;
  }

  // Each display number addresses one four-digit half of the TM1638 module.
  uint8_t integerDigits[5];
  uint8_t integerDigitCount = 0;
  uint16_t remaining = integerPart;
  do {
    integerDigits[integerDigitCount++] = remaining % 10;
    remaining /= 10;
  } while (remaining > 0);

  const uint8_t requiredDigits =
    integerDigitCount + (hasFraction ? 1 : 0) + (negative ? 1 : 0);
  if (requiredDigits > 4) {
    SendErrorCode(ERR_CODE_INVALID_PARAM);
    return;
  }

  static const uint8_t digitSegments[] = {
    0x3F, 0x06, 0x5B, 0x4F, 0x66,
    0x6D, 0x7D, 0x07, 0x7F, 0x6F
  };
  const uint8_t firstDigit = display * 4;

  for (uint8_t i = 0; i < 4; ++i)
    tm.displayDig(firstDigit + i, 0);

  uint8_t position = firstDigit;
  if (hasFraction)
    tm.displayDig(position++, digitSegments[fraction]);

  for (uint8_t i = 0; i < integerDigitCount; ++i) {
    uint8_t segments = digitSegments[integerDigits[i]];
    if (hasFraction && i == 0)
      segments |= 0x80;
    tm.displayDig(position++, segments);
  }

  if (negative)
    tm.displayDig(position, 0x40);
}

void sendCommand(const String &cmd) {
  uint8_t checksum = 0;

  // Calculate XOR checksum.
  for (size_t i = 0; i < cmd.length(); ++i) {
    checksum ^= (uint8_t)cmd[i];
  }

  // Send command.
  Serial.print(cmd);
  Serial.print('*');

  // Send checksum as two hexadecimal digits.
  if (checksum < 0x10) {
    Serial.print('0');
  }

  Serial.print(checksum, HEX);
  Serial.print('\n');
}