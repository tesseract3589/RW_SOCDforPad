# Rain World mod - SOCD for Virtual Controller

**이 프로젝트의 코드와 아키텍쳐는 AI를 사용하여 만들었습니다.**
**The code and project architecture was made by AI.**

![SOCD for Virtual Controller 로고와 Virtual Controller의 좌우 이동 예시](thumbnail.png)

**Rain World에서 반대 방향을 함께 누르면 나중에 누른 방향이 우선합니다.** 나중에 누른 키를 떼면 계속 누르고 있던 방향으로 돌아갑니다. 이 방식을 Last Win SOCD라고 합니다.

Windows용 [Virtual Controller](https://sourceforge.net/projects/vjoy-controller/) 사용자를 위한 모드입니다. **프로필 자동 감지는 이 프로그램의 vXbox 360과 vJoy 출력만 지원합니다.** 한 번에 로컬 플레이어 한 명에게 적용됩니다.

[릴리스 다운로드](https://github.com/tesseract3589/RW_SOCDforPad/releases) · [설치](#설치) · [자동 감지](#자동-감지) · [문제 해결](#문제-해결) · [English](#english-quick-start)

## 어떻게 작동하나요?

왼쪽을 누른 채 오른쪽을 추가로 누르면 캐릭터가 곧바로 오른쪽으로 방향을 바꿉니다. 왼쪽 키를 다시 누를 필요가 없습니다.

| 순서 | 손가락으로 하는 동작 | 누르고 있는 키 | 게임에 전달할 방향 |
| --- | --- | --- | --- |
| 1 | 왼쪽을 누릅니다 | ← | ← 왼쪽 |
| 2 | 왼쪽을 유지하고 오른쪽을 누릅니다 | ← → | **→ 오른쪽** |
| 3 | 오른쪽만 뗍니다 | ← | **← 왼쪽** |
| 4 | 왼쪽도 뗍니다 | 없음 | 중립 |

**가상 패드에서 왜 원래 키가 필요할까요?** 가상 스틱은 보통 좌우 위치를 숫자 하나로 전달합니다. 두 키를 함께 눌러 서로 상쇄된 경우와 양쪽을 모두 뗀 경우에 똑같이 `0`이 들어올 수 있습니다. 이 값만으로는 어느 키가 나중에 눌렸는지 알 수 없습니다.

1. 모드가 Virtual Controller에 저장된 설정에서 스틱을 움직이는 원래 키를 찾습니다.
2. 게임을 조작하는 동안 해당 키가 눌린 순서를 확인합니다. 평소에는 원래 스틱 값을 그대로 사용합니다.
3. 반대 방향이 겹치면 나중에 누른 쪽을 선택합니다. 그 키를 뗐을 때 다른 쪽을 계속 누르고 있으면 해당 방향을 복원합니다.

좌우와 상하는 따로 계산하므로 대각선도 사용할 수 있습니다. 처음부터 두 키가 같은 시점에 감지되면 순서를 정할 수 없어 중립으로 처리합니다. 메뉴와 일시 정지 중에는 입력을 보정하지 않습니다.

## 설치

1. 게임을 종료하고 [GitHub Releases](https://github.com/tesseract3589/RW_SOCDforPad/releases)의 **Assets**에서 `SOCD-for-Virtual-Controller-v0.3.1.zip`을 다운로드합니다. `Source code`는 개발용 소스입니다.
2. 압축을 풀고 **`socdforpad` 폴더 전체**를 아래 경로에 복사합니다. Steam 라이브러리에서 Rain World의 **관리 → 로컬 파일 보기**를 선택하면 게임 폴더가 열립니다.

   ```text
   Rain World/
   └── RainWorld_Data/StreamingAssets/mods/
       └── socdforpad/
           ├── modinfo.json
           ├── thumbnail.png
           ├── LICENSE.txt
           └── plugins/
               └── SOCDforPad.dll
   ```

3. Virtual Controller에서 사용할 패드를 켭니다. Rain World를 실행하고 **리믹스 → SOCD for Virtual Controller 체크 → 적용 → 게임 재시작** 순서로 진행합니다.
4. 게임의 조작 설정에서 내 플레이어에 가상 패드를 지정합니다. 기본 대상은 1P입니다. 다른 플레이어라면 모드의 **입력** 탭에서 플레이어 번호를 맞춥니다.
5. 입력 표시창은 **기본적으로 숨겨져 있습니다.** 확인하려면 **리믹스 → SOCD for Virtual Controller → 입력 → UI display**를 켜고 위 표의 순서대로 눌러 보세요. 축 반전 전 가로 출력이 `-1 → +1 → -1 → 0`으로 바뀌면 정상입니다. 표시창을 꺼도 SOCD는 계속 작동합니다.

> **vJoy 처음 연결 시** 왼쪽이나 오른쪽 하나, 위나 아래 하나를 차례로 눌러 주세요. 모드가 각 축의 실제 부호를 확인합니다. 아직 방향을 확인하지 못한 축에는 원래 패드 값을 사용합니다.

## 자동 감지

**장치 종류는 `Auto`, 출력 번호는 `0`이 기본값입니다.** 보통 그대로 두면 됩니다. 장치가 여러 개이거나 Steam Input에서 이름이 달라졌다면 **리믹스 → SOCD for Virtual Controller → 출력 장치**에서 선택할 수 있습니다.

| 설정 | 자동으로 고르는 기준 | 직접 지정할 때 |
| --- | --- | --- |
| 패드 모델 | 장치 이름과 하드웨어 이름에 `vJoy`가 있으면 vJoy를 선택합니다. 그 외에는 Xbox 프리셋이나 Xbox·XInput 이름을 확인합니다. | `vXbox` 또는 `vJoy` |
| vXbox 출력 번호 | 활성화된 첫 번째 vXbox | 1~4 |
| vJoy 출력 번호 | X/Y 이동 키가 있는 가장 낮은 번호의 vJoy | 1~16 |

플레이어 번호는 **게임에서 누구를 조작하는지**, 출력 번호는 **Virtual Controller에서 어느 장치에 키를 보냈는지**를 뜻합니다. 예를 들어 1P가 vJoy 3번을 사용하면 플레이어는 `1`, vJoy 출력 번호는 `3`입니다. vXbox 1번과 vJoy 1번은 별개로 처리합니다.

### 키를 추가하거나 삭제했다면

Virtual Controller의 **Controls 설정 창을 닫아** 변경 사항이 `Profiles/Autosave.vcd`에 저장되도록 합니다. 모드는 게임 시작, 패드 연결·해제, 게임으로 돌아올 때 이 파일을 다시 읽습니다. 실행 중에도 1초마다 파일 변경 여부를 확인합니다. 다른 이름의 프로필을 불러오기만 하면 자동 저장 파일이 그대로일 수 있습니다.

**UI display**에서 `vXbox1 L2 R2 D1 U1`은 vXbox 1번에 왼쪽·오른쪽 키가 각각 2개, 아래·위 키가 각각 1개라는 뜻입니다. `[LR]`은 좌우 키가 모두 눌린 상태입니다. `raw`는 원래 축 값이고 화살표 오른쪽은 보정한 값입니다.

### 지원하는 입력

| 입력 방식 | 사용할 설정 |
| --- | --- |
| Virtual Controller에서 키보드 키를 vXbox 왼쪽 스틱 또는 vJoy X/Y축에 연결 | **가상 스틱**과 **프로필 자동 감지** 모두 켜기 |
| 다른 키보드 기반 가상 패드 또는 자동 감지 실패 | **가상 스틱**을 켜고 **프로필 자동 감지**를 끈 뒤 원래 이동 키를 수동 지정 |
| Rain World에서 각 방향을 별도 패드 버튼으로 지정 | **가상 스틱** 끄기. 게임의 버튼 배치와 누르고 있는 시간을 사용합니다. |

자동 감지는 Windows용 Virtual Controller 1.0.7.2의 키보드 `Press`가 X/Y축의 `Increase`, `Decrease`, `SetIncrease`, `SetDecrease`에 연결된 경우를 지원합니다. 트리거, 오른쪽 스틱, POV, 매크로는 자동으로 이동 키에 포함하지 않습니다. 일반 아날로그 스틱 하나만으로는 서로 반대인 두 입력의 순서를 알아낼 수 없습니다.

## 문제 해결

| 증상 | 확인할 내용 |
| --- | --- |
| 리믹스 목록에 모드가 없음 | `mods/socdforpad/modinfo.json`이 있는지 확인하세요. 압축을 풀 때 폴더가 두 번 중첩될 수 있습니다. |
| 표시창에 `PadButtons`가 뜨거나 키 개수가 0임 | 가상 스틱과 자동 감지가 켜졌는지 확인합니다. 모델이나 출력 번호가 잘못 잡혔다면 직접 선택하세요. 자동 저장 파일이 없으면 수동 설정을 사용합니다. |
| 실물 Xbox 패드나 다른 패드가 vXbox로 잡힘 | 이름만으로 실물과 가상 Xbox 패드를 완전히 구분할 수 없습니다. 게임에서 사용할 장치를 지정하고 필요하면 가상 스틱을 끄세요. |
| 키를 바꿔도 예전 키가 작동함 | Virtual Controller에서 변경한 설정이 자동 저장됐는지, 수동 설정을 사용 중인지 확인합니다. 파일이 저장 중이거나 불완전하면 마지막 정상 설정을 유지하고 다시 읽습니다. |
| 양쪽을 눌러도 `[LR]`이 뜨지 않음 | 원래 키 입력이 게임에 전달되는지 확인하세요. 키보드 잠금 기능이나 다른 입력 모드도 확인합니다. |
| vJoy 상하가 예상과 다름 | 게임에서 vJoy의 X/Y축이 이동에 연결됐는지 확인하고 단독 방향을 먼저 눌러 주세요. 다시 연결하면 축 방향을 새로 확인합니다. |

모드가 찾는 파일은 Virtual Controller 설치 폴더 아래 `Profiles/Autosave.vcd`입니다. 설치 정보와 Windows의 기본 Program Files 경로를 확인합니다. 원본 프로필을 수정하거나 누른 키의 기록을 파일로 남기지 않습니다.

- 리믹스 설정은 `%USERPROFILE%\AppData\LocalLow\Videocult\Rain World\ModConfigs\rw.socdforpad.txt`에 저장됩니다.
- 오류를 확인하려면 게임 폴더의 `BepInEx/LogOutput.log`에서 `SOCD for Virtual Controller`를 검색하세요.
- 모드를 끄려면 리믹스에서 체크를 해제한 뒤 적용하고 재시작합니다.

## Rain Meadow

Rain Meadow는 선택 사항입니다. 이 모드는 로컬 플레이어의 이동만 보정합니다. 아레나에서는 **1P**를 선택하세요. Rain Meadow가 채팅 입력을 차단하는 동안 보정을 멈추고 이전 방향 기록을 초기화합니다.

확인한 Rain Meadow 0.1.17.2의 기본 동기화 필수 목록과 금지 목록에는 이 모드가 없습니다. [호스트의 모드 허용 설정](https://github.com/henpemaz/Rain-Meadow/releases)에 따라 입장 조건이 달라질 수 있습니다.

**검증 범위**는 Rain World v1.11.8 기준 빌드, 실제 vXbox 설정 파일, 모의 vJoy 입력, Rain Meadow의 입력 경로 검사와 모의 테스트입니다. vJoy 실기와 두 PC 간 온라인 플레이는 아직 검증하지 않았습니다.

## English quick start

SOCD for Virtual Controller gives the last pressed direction priority in Rain World. Hold Left, press Right, then release Right. You move left, right, then left again.

**Automatic profile detection works only with vXbox 360 and vJoy outputs from [Virtual Controller](https://sourceforge.net/projects/vjoy-controller/) for Windows.**

1. Download `SOCD-for-Virtual-Controller-v0.3.1.zip` from [Releases](https://github.com/tesseract3589/RW_SOCDforPad/releases). Extract the `socdforpad` folder into `Rain World/RainWorld_Data/StreamingAssets/mods/`.
2. Enable **SOCD for Virtual Controller** in Remix, apply and restart. Assign the virtual controller to the selected local player.
3. Windows Virtual Controller users can leave **Pad model** on **Auto**. The mod reads keyboard bindings for vXbox 360 and vJoy X/Y axes from `Profiles/Autosave.vcd`. Close the Controls window to save changes. If the device name is ambiguous, choose the model and output number in **Devices**.
4. For vJoy, press one direction on each axis separately after connecting. For other keyboard-driven sticks, turn off auto-detection and bind the source keys manually. For individual pad buttons, turn off **Virtual stick**.
5. The input overlay is hidden by default. Turn on **Remix → SOCD for Virtual Controller → Input → UI display** to see it. SOCD works with the overlay off.

vJoy hardware and live Rain Meadow sessions still need playtesting. Use player 1 in online Arena and follow the host's mod rules.

## 개발 및 빌드

Windows의 .NET Framework C# 컴파일러와 로컬 Rain World 설치본의 DLL을 사용합니다. PowerShell에서 저장소 루트를 열고 다음 명령을 실행합니다.

```powershell
.\Build.ps1 -Package
```

설치 위치가 다르면 `-GameDir 'D:\SteamLibrary\steamapps\common\Rain World'`를 추가하세요. 테스트를 통과하면 `dist/socdforpad/`와 GitHub Releases용 ZIP이 생성됩니다. 빌드는 게임 폴더를 수정하지 않습니다. Rain Meadow가 설치돼 있다면 `.\tests\CheckMeadow.ps1`로 호환성 검사를 실행할 수 있습니다.

| 파일 | 역할 |
| --- | --- |
| [VirtualController.cs](src/VirtualController.cs) | 프로필 변경 감지와 모델별 이동 키 선택 |
| [LastWin.cs](src/LastWin.cs) | 입력 순서 판정, 축 방향 확인, 이전 방향 복귀 |
| [Plugin.cs](src/Plugin.cs) | 게임 이동 입력과 연결, 채팅 및 메뉴 처리 |
| [PadOptions.cs](src/PadOptions.cs) | 한국어·영어 리믹스 설정 화면 |

[MIT License](LICENSE) · tesseract3589
