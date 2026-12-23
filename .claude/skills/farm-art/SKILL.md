---
name: farm-art
description: 유니티 화면에 쓰는 그림(예시 작물·타이틀 로고·QR·빛 효과·말풍선)과 소리(효과음·종소리·배경음)를 고치거나 새로 만든다. "타이틀 글자 바꿔줘", "말풍선 색 바꿔줘", "반짝임 모양 바꿔줘", "굴러가는 소리 바꿔줘", "배경음 더 조용하게", 새 그림이나 새 소리가 필요할 때 사용한다. 밭·나무·헛간·구름 같은 3D 배경과 작물 모델, 배치나 위치를 바꿀 때는 unity-screen을 쓴다.
---

# 화면 그림 고치기

`Assets/03_Resources`의 `Crops`, `Effects`, `UI`에 있는 PNG는 전부 [art.py](art.py)의 SVG 코드에서 나온다(`Models`의 모델과 질감은 `FarmModels.cs`가 만든다). PNG를 직접 고치면 다음 실행 때 사라지므로 `art.py`를 고친 뒤 다시 만든다.

```bash
python -X utf8 .claude/skills/farm-art/art.py TitleLogo Badge   # 고친 것만. 이름을 빼면 전부
```

사용자가 `Assets/03_Resources`의 파일을 직접 만든 그림으로 바꿨을 수 있다. 실행 전에 `git log --oneline -- <파일>`과 `git status`로 확인하고, 바뀐 파일이면 덮어쓰기 전에 물어본다.

## 그림 규칙

- 예시 작물의 모양, 크기, 테두리 굵기는 폰에서 보내는 그림(`server/public/index.html`)과 같아야 한다. 한쪽만 바꾸면 실제 작물과 예시가 달라 보인다.
- 글자는 이미지로 굽는다. 유니티에 한글 폰트 에셋을 넣지 않기 위해서다. Noto Sans KR이 설치된 PC에서 실행한다.

## 새 그림을 추가할 때

`svg('이름', 폭, 높이, viewBox, 내용)`을 추가하고 `FOLDER`에 저장 폴더를 적는다. 유니티로 가져온 뒤 아래처럼 설정한다. 이미 있는 그림은 `.meta`에 설정이 남아 있어 다시 할 필요가 없다.

- Texture Type `Sprite`, Single, 밉맵 켜기, Clamp, 압축 없음
- Pixels Per Unit: 효과 100
- `Effects`의 빛 효과(Glow, Ring, Sparkle, Beam)는 흰색으로 그린다. 색은 유니티에서 입히고 `Ddaegul/Glow` 재질로 더해 그린다. Beam만 피벗이 아래 가운데다.

끝나면 unity-screen 스킬로 캡처해 확인한다.

## 소리

`Assets/03_Resources/Sounds`의 WAV는 [sound.py](sound.py)가 파이썬 표준 라이브러리만으로 합성한다. 그림처럼 WAV를 직접 고치지 않는다.

```bash
python -X utf8 .claude/skills/farm-art/sound.py Pop Roll   # 고친 것만. 이름을 빼면 전부
```

- 효과음은 최대 0.8, 배경음(`AmbientDay`, `AmbientNight`)은 0.5로 맞춰 저장한다. 실제 크기는 유니티의 `volume` 값(작물 `Crop.Play`, `FarmInput.chimeVolume`, `DayCycle.ambienceVolume`)으로 조절한다.
- 배경음은 끝을 앞부분에 겹쳐 이음매 없이 반복된다. 길이를 바꿔도 `loop()`를 거친다.
- 종소리 `Chime_0`~`7`은 도레미솔라 5음계라 아무렇게나 눌러도 어울린다. 화면 왼쪽부터 낮은 음이다.
- 새 소리를 유니티에 넣을 때 20초 넘는 소리는 Load Type을 Compressed In Memory로 바꾼다.
