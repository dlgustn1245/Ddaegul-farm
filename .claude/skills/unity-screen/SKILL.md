---
name: unity-screen
description: 열려 있는 유니티 에디터에서 MainScene 화면을 배치·수정하고 1920×1080으로 캡처해 확인한다. 작물·배경·카메라·조명·타이틀·QR의 위치나 크기 변경, 프리팹 모양 수정, "화면 보여줘", "캡처해줘", 유니티 화면이 설계와 맞는지 확인할 때 사용한다. 화면만 다루며 동작 로직은 만들지 않는다.
---

# 유니티 화면 수정과 캡처

에디터는 Unity MCP의 `Unity_RunCommand`로 조작한다. 도구가 없거나 연결되지 않으면 씬 파일을 직접 고치지 말고 사용자에게 에디터 연결을 요청한다. 열려 있는 에디터는 파일 변경을 모르고 덮어쓸 수 있다.

## 순서

1. **상태 확인.** 활성 씬이 `Assets/01_Scenes/MainScene.unity`인지, `isDirty`와 플레이 모드가 아닌지 본다. 저장하지 않은 변경이 있으면 사용자가 작업 중인 것이므로 저장하기 전에 물어본다.
2. **수정.** 기존 오브젝트는 `result.RegisterObjectModification(obj)` 뒤에 바꾼다. 그래야 사용자가 Ctrl+Z로 되돌릴 수 있다. 여러 작물에 공통인 변경은 씬이 아니라 `Assets/04_Prefabs`의 프리팹에 한다(`PrefabUtility.LoadPrefabContents` → `SaveAsPrefabAsset` → `UnloadPrefabContents`).
3. **저장.** `EditorSceneManager.MarkSceneDirty` 후 `SaveScene`.
4. **캡처.** [capture.cs](capture.cs) 내용을 그대로 `Unity_RunCommand`의 `Code`로 넘긴다. `Temp/screen.png`(git 제외)가 생기면 Read로 열어 눈으로 확인한다.
5. **콘솔 확인.** `Unity_GetConsoleLogs`로 오류와 경고를 본다.

`Unity_Camera_Capture`는 화면 위에 겹치는 UI(타이틀, QR)를 찍지 못한다. `capture.cs`는 UI를 따로 찍어 합친 뒤 원래대로 돌려놓으며 씬을 바꾸지 않는다.

## 어디를 고칠까

| 바꿀 것 | 고칠 곳 |
|---|---|
| 작물 크기 | 프리팹 루트의 Scale (0.6). 걷는 속도(`walkSpeed`), 굴러가는 속도(`rollSpeed`)도 함께 본다 |
| 밭·언덕·나무·헛간·울타리의 모양과 위치 | `Assets/02_Scripts/Editor/FarmModels.cs`를 고치고 메뉴 `Tools > 감자밭 > 배경 다시 만들기`. 씬의 `World`를 지우고 새로 만들므로 `World` 아래를 손으로 고치면 사라진다 |
| 작물 모양 | `server/public/index.html`의 `<path>`를 고치고 `Tools > 감자밭 > 작물 모델 다시 만들기` |
| 시간대 색, 해·달·헛간 불빛 | `DayCycle` 오브젝트 |
| 카메라 | `Main Camera`. 위치나 화각을 바꾸면 `Field.cs`의 화면 끝 계산(`EdgeAt`)과 초점 거리(`FarmPostProcess`)도 맞춘다 |

작물이 다닐 수 있는 범위 같은 배치 규칙은 CLAUDE.md의 "유니티 화면"에 있다.

## 자주 걸리는 것

- 클래스는 `internal class CommandScript : IRunCommand`여야 한다.
- `FindFirstObjectByType`은 6000.7에서 사용 중단됐다. `FindAnyObjectByType`이나 `GameObject.Find`를 쓴다.
- UI 그림은 `raycastTarget = false`로 둔다. 작물 터치를 가로채지 않게 하기 위해서다.
- `System.Reflection`은 쓸 수 없다. private 필드는 건드리지 말고 public 필드나 메서드로 시험한다.
- 플레이 모드의 움직임(등장, 굴러가기, 퇴장)은 명령 사이가 몇 초씩 걸려 놓치기 쉽다. `Time.timeScale`을 0.05~0.15로 낮추고 찍은 뒤 1로 되돌린다.
- 시간대는 `DayCycle`의 `time`으로 정한다(0.2 낮, 0.5 노을, 0.7 밤). 에디터 모드에서는 값을 넣은 뒤 `Apply()`를 불러야 화면에 반영된다. 하늘 재질 파일도 함께 바뀌므로 찍고 나면 0.1로 되돌린다.
- 에디터 창에 포커스가 없으면 `InputSystem.QueueStateEvent` 같은 가짜 입력이 플레이 모드에 닿지 않는다. 터치는 `FarmInput.Press(화면 좌표, false)`를 직접 불러 확인하고, 실제 클릭은 사용자에게 부탁한다.
- 플레이 중에 스크립트를 고치면 에디터 연결이 끊긴다. 플레이를 멈추고 고친다. 다시 컴파일된 직후의 첫 명령은 실패할 수 있으니 간단한 명령을 한 번 보낸 뒤 진행한다.
- `Mesh`, `Image`는 실행 환경의 네임스페이스와 이름이 겹친다. `UnityEngine.Mesh`처럼 끝까지 적는다.

## 녹화 (README)

1. `farm-server` 스킬로 시험 서버를 켜고 플레이 모드에서 `serverUrl`을 바꾼다. 주소를 바꾼 직후에는 모든 작물이 새로 온 것으로 표시되니 말풍선이 사라지도록 15초쯤 기다린다. 도착 장면은 녹화 직전에 curl로 하나를 보내 만든다.
2. `capture.cs`의 `Seconds`를 13으로 바꾸고, 시간대와 `Touches`를 정해 `Code`로 넘긴다.
3. `Temp/rec/done.txt`가 생기면 묶는다. 화면 전체가 움직여 GIF로는 10MB가 넘고 색이 깨지므로 움직이는 WebP로 만든다(4MB쯤).

```bash
python -X utf8 -c "
from PIL import Image; import glob
fs=[Image.open(f).convert('RGB') for f in sorted(glob.glob('Temp/rec/[0-9]*.jpg'))]
fs[0].save('docs/demo.webp', save_all=True, append_images=fs[1:], duration=83, loop=0, quality=60, method=3)"
```
