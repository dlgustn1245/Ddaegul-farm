---
name: farm-server
description: 감자밭 서버를 켜고 폰 없이 예시 작물을 보내 시험한다. 유니티 로직을 시험할 작물이 필요할 때, "작물 보내줘", "서버 켜줘", "테스트 데이터 넣어줘", 30개 초과 퇴장이나 삭제·복원 확인, 서버나 모바일 페이지를 고친 뒤 확인할 때 사용한다.
---

# 서버 켜고 작물 보내기

명령은 저장소 루트의 Bash 기준이다.

## 켜기

실제로 받은 그림(`server/data`)에 시험용 그림이 섞이지 않도록 임시 폴더로 켠다. 백그라운드로 실행하고 끝나면 그 작업만 종료한다.

```bash
HOST=127.0.0.1 ADMIN_KEY=test DATA_DIR="$(mktemp -d)" node server/server.js
```

사용자가 폰으로 접속하거나 실제 전시용으로 켤 때는 `npm start --prefix server`를 쓴다. 이때는 `server/data`와 `server/.env`의 비밀키를 사용한다. 이미 3000번 포트가 쓰이고 있으면 사용자가 켜 둔 서버일 수 있으니 끄지 말고 `PORT=3001`로 따로 켠다.

## 보내기·확인·삭제

```bash
S=http://localhost:3000; A=Assets/03_Resources/Crops/Sample
curl -s --data-binary @$A/Sample_Potato_A.png     "$S/drawings?crop=potato"
curl -s --data-binary @$A/Sample_SweetPotato.png  "$S/drawings?crop=sweetpotato"
curl -s --data-binary @$A/Sample_Carrot.png       "$S/drawings?crop=carrot"
curl -s $S/drawings                                        # 화면에 있어야 할 목록
curl -s -X DELETE -H "x-admin-key: test" $S/drawings/<id>  # 성공하면 본문 없이 204
```

`npm start`로 켠 서버에서 지울 때는 키를 화면에 출력하지 않도록 `-H "x-admin-key: $(sed -n 's/^ADMIN_KEY=//p' server/.env)"`로 넘긴다.

## 작물을 많이 채우기

전송은 1분에 30장까지라 반복 전송으로는 31개를 만들 수 없다. 켜기 전에 폴더를 미리 채운다. 파일 이름은 `<숫자>-<potato|sweetpotato|carrot>.png`이고 숫자가 작을수록 오래된 그림이다.

```bash
D="$(mktemp -d)"; for i in $(seq 1 30); do cp Assets/03_Resources/Crops/Sample/Sample_Potato_B.png "$D/$i-potato.png"; done
HOST=127.0.0.1 ADMIN_KEY=test DATA_DIR="$D" node server/server.js
```

이 상태에서 하나를 더 보내면 1번이 `old/`로 빠진다.

## 유니티에서 보기

플레이 모드에서 `FarmServer`의 `serverUrl`을 `http://127.0.0.1:<포트>`로 바꾸면 다음 조회부터 이 서버의 작물이 나온다. 플레이 모드에서 바꾼 값이라 씬에는 남지 않는다. 유니티의 삭제 키(`admin-key.txt`)는 시작할 때 한 번 읽으므로, 시험 서버의 삭제는 위의 curl로 한다.

## 거절될 때

| 응답 | 뜻 |
|---|---|
| 400 `not a drawing` | PNG 크기가 `server.js`의 `SIZE`와 다르다 |
| 413 | 300KB 초과 |
| 429 | 최근 1분 동안 30장을 받았다 |
| 403 | 관리자 키가 틀렸거나 서버에 `ADMIN_KEY`가 없다 |

서버나 `index.html`을 고쳤다면 `npm test --prefix server`도 돌린다. 모바일 화면은 자동 테스트가 없으므로 브라우저를 390×844로 열어 그리기부터 전송까지 눌러 본다.
