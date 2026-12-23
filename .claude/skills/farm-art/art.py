"""유니티 화면 그림을 SVG로 그려 Assets/03_Resources 에 PNG로 저장한다.

python art.py                   전부
python art.py TitleLogo Badge   이름을 준 것만
"""
import subprocess, sys, tempfile
from pathlib import Path

ART = Path(__file__).resolve().parents[3] / 'Assets/03_Resources'
FOLDER = {'Sample_Potato_A': 'Crops/Sample', 'Sample_Potato_B': 'Crops/Sample', 'Sample_SweetPotato': 'Crops/Sample',
          'Sample_Carrot': 'Crops/Sample',
          'AppIcon': 'UI', 'TitleLogo': 'UI', 'QrPanel': 'UI', 'Qr': 'UI', 'QrCaption': 'UI',
          'Glow': 'Effects', 'Ring': 'Effects', 'Sparkle': 'Effects', 'Beam': 'Effects', 'Dust': 'Effects',
          'Badge': 'Effects'}
out={}
def svg(name,w,h,vb,body): out[name]=(w,h,f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{vb}">{body}</svg>')

# ---------- 작물 예시: 폰이 보내는 그림과 같은 크기·같은 모양
PO='M40 85C35 45 80 25 120 32C165 38 185 70 172 105C160 138 110 148 75 138C52 131 43 112 40 85Z'
SW='M10 66C40 24 110 14 160 32C195 44 222 56 232 64C215 82 185 102 140 108C90 114 40 100 10 66Z'
CA='M60 58C86 48 112 62 110 88C107 122 84 176 62 176C38 176 13 122 10 88C8 62 34 48 60 58Z'
LEAF='M46 56C28 50 14 36 18 22C30 18 42 26 48 38C44 22 50 10 60 10C70 10 76 22 72 38C78 26 90 18 102 22C106 36 92 50 74 56'
L='stroke-linecap="round" stroke-linejoin="round" fill="none"'
def crop(name,shape,fill,w,h,vb,ink,leaf=''): svg(name,w,h,vb,f'<clipPath id="c"><path d="{shape}{leaf}"/></clipPath><path d="{leaf}" fill="#8ABD74"/><path d="{shape}" fill="{fill}"/><g clip-path="url(#c)" {L}>{ink}</g><g {L} stroke="#222" stroke-width="3"><path d="{leaf}"/><path d="{shape}"/></g>')
crop('Sample_Potato_A',PO,'#F3EEE2',725,600,'35 26 145 120','''<path d="M82 72c2-6 8-6 10 0M122 68c2-6 8-6 10 0" stroke="#2F6FDE" stroke-width="5"/><path d="M88 100c10 12 28 12 38-2" stroke="#E5484D" stroke-width="5"/><path d="M60 92c4-3 8 3 12 0M142 92c4-3 8 3 12 0" stroke="#E5484D" stroke-width="4"/><path d="M96 44l6-8 6 8 6-8 6 8" stroke="#3E9B4F" stroke-width="5"/>''')
crop('Sample_Potato_B',PO,'#F3EEE2',725,600,'35 26 145 120','''<path d="M86 74h.1M128 72h.1" stroke="#222" stroke-width="10"/><path d="M98 98c5 6 14 6 20 0" stroke="#222" stroke-width="5"/><path d="M66 92h.1M150 90h.1" stroke="#F5C542" stroke-width="13"/><path d="M78 56c5-4 10-5 15-3M120 52c5-2 10-1 15 3" stroke="#222" stroke-width="4"/>''')
crop('Sample_SweetPotato',SW,'#EFE6EA',1160,490,'5 14 232 98','''<path d="M74 56c2-6 8-6 10 0M112 52c2-6 8-6 10 0" stroke="#222" stroke-width="5"/><path d="M82 76c8 9 24 9 32-2" stroke="#E5484D" stroke-width="5"/><path d="M150 44l8 36M168 46l7 34M186 52l5 24" stroke="#2F6FDE" stroke-width="6"/>''')
crop('Sample_Carrot',CA,'#F8CDA4',600,850,'0 8 120 170','''<path d="M44 92h.1M76 92h.1" stroke="#222" stroke-width="11"/><path d="M44 108C51 122 69 122 76 108" stroke="#222" stroke-width="5"/><path d="M28 106h.1M92 106h.1" stroke="#E5484D" stroke-width="12"/><path d="M46 146h14M64 156h10" stroke="#F5C542" stroke-width="5"/>''',LEAF)

# ---------- UI (글자는 이미지로 구워 폰트 에셋이 필요 없다)
F="font-family=\"'Noto Sans KR'\""
mini=lambda x,y,s,shape,fill,face,r:f'<g transform="translate({x} {y}) rotate({r}) scale({s})"><path d="{shape}" fill="{fill}" stroke="#222" stroke-width="7" stroke-linejoin="round"/><g {L} stroke="#222" stroke-width="7">{face}</g></g>'
svg('TitleLogo',840,200,'0 0 420 100',
  mini(-18,2,.56,PO,'#F3EEE2','<path d="M86 76h.1M128 74h.1" stroke-width="13"/><path d="M98 100c5 6 14 6 20 0"/>',-6)
  +f'<text x="92" y="67" {F} font-weight="900" font-size="44" letter-spacing="0" fill="#FFF9EA" stroke="#222" stroke-width="8" stroke-linejoin="round" paint-order="stroke">데굴데굴 감자밭</text>')
# 대표 아이콘. 16px에서도 보이도록 테두리와 눈을 굵게, 잎을 크게 그린다.
svg('AppIcon',1024,1024,'0 0 200 200',f'''<defs>
  <linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FBF0D6"/><stop offset="1" stop-color="#EED3A2"/></linearGradient>
  <clipPath id="p"><path d="{PO}"/></clipPath></defs>
  <g {L}><path d="M102 72C105 58 104 48 99 38" stroke="#222" stroke-width="21"/><path d="M102 72C105 58 104 48 99 38" stroke="#7DB765" stroke-width="8"/></g>
  <g stroke="#222" stroke-width="8" stroke-linejoin="round"><path d="M98 41C82 49 52 44 40 17C68 4 96 14 98 41Z" fill="#8ECB74"/><path d="M98 41C98 17 125 0 156 9C151 38 122 52 98 41Z" fill="#A5DB88"/></g>
  <g {L} stroke="#5E9A4B" stroke-width="3.5"><path d="M57 23C69 25 79 29 87 35M140 17C127 20 116 26 109 33"/></g>
  <g transform="translate(-23 29) scale(1.14)"><path d="{PO}" fill="url(#g)"/>
    <g clip-path="url(#p)"><path d="M30 104C62 142 150 142 184 84V160H30Z" fill="#DDB87F" opacity=".55"/><ellipse cx="76" cy="50" rx="17" ry="7" transform="rotate(-24 76 50)" fill="#fff" opacity=".8"/>
      <g {L} stroke="#C99F63" stroke-width="4"><path d="M140 48q5 3 10 1M60 114q5 3 9 1M140 112q5 2 9-1"/></g></g>
    <path d="{PO}" fill="none" stroke="#222" stroke-width="7" stroke-linejoin="round"/>
    <ellipse cx="68" cy="95" rx="9" ry="6" fill="#F59A8B"/><ellipse cx="146" cy="92" rx="9" ry="6" fill="#F59A8B"/>
    <circle cx="85" cy="80" r="7.5" fill="#222"/><circle cx="129" cy="78" r="7.5" fill="#222"/><circle cx="87.5" cy="77" r="2.6" fill="#fff"/><circle cx="131.5" cy="75" r="2.6" fill="#fff"/>
    <path d="M98 92C101 101 113 101 116 91" {L} stroke="#222" stroke-width="6"/></g>''')
svg('QrPanel',440,440,'0 0 220 220','<rect x="1.5" y="1.5" width="217" height="217" rx="14" fill="#fff" stroke="#222" stroke-width="3"/>')
# https://farm.lhsdev.info 의 QR(버전 2, 복원 수준 M). 한 줄이 16진수 하나, 왼쪽 칸이 높은 비트다.
# 주소가 바뀌면 npm 안의 qrcode-terminal/vendor/QRCode 로 다시 뽑아 바꾼다.
QR = """1fd0c7f 1052841 175ce5d 174c95d 175d15d 1040c41 1fd557f 000be00 13f6297 02ace3e 1fdeac9 169216f 18d8161
1035792 1ac0b5f 149902d 17f39f6 001a916 1fd1151 105ef11 17577f0 17514c3 174e99f 1048037 1fd1349""".split()
svg('Qr',376,376,'0 0 376 376','<rect width="376" height="376" fill="#fff"/><path shape-rendering="crispEdges" d="'
  +''.join(f'M{25+13*x} {25+13*y}h13v13h-13z' for y,row in enumerate(QR) for x in range(25) if int(row,16)>>(24-x)&1)+'"/>')
svg('QrCaption',440,80,'0 0 220 40',f'<text x="110" y="29" text-anchor="middle" {F} font-weight="700" font-size="25" fill="#222" stroke="#FFF9EA" stroke-width="6" stroke-linejoin="round" paint-order="stroke">QR로 참여하기</text>')  # 밤하늘에서도 읽히게 밝은 테두리

# ---------- 효과 (흰색으로 그려 두고 유니티에서 색을 입힌다. 테두리 없음)
svg('Glow',256,256,'0 0 256 256','<defs><radialGradient id="r"><stop offset="0" stop-color="#fff"/><stop offset=".22" stop-color="#fff" stop-opacity=".62"/><stop offset=".55" stop-color="#fff" stop-opacity=".16"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs><circle cx="128" cy="128" r="128" fill="url(#r)"/>')
svg('Ring',256,256,'0 0 256 256','<defs><filter id="b" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="5"/></filter></defs><circle cx="128" cy="128" r="104" fill="none" stroke="#fff" stroke-width="10" filter="url(#b)"/><circle cx="128" cy="128" r="104" fill="none" stroke="#fff" stroke-width="3"/>')
svg('Sparkle',128,128,'0 0 128 128','<defs><filter id="b"><feGaussianBlur stdDeviation="6"/></filter></defs><circle cx="64" cy="64" r="18" fill="#fff" opacity=".7" filter="url(#b)"/><path d="M64 4C68 46 82 60 124 64C82 68 68 82 64 124C60 82 46 68 4 64C46 60 60 46 64 4Z" fill="#fff"/>')
svg('Beam',128,512,'0 0 128 512','<defs><linearGradient id="v" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".7" stop-color="#fff" stop-opacity=".55"/><stop offset="1" stop-color="#fff" stop-opacity=".9"/></linearGradient><linearGradient id="h"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".5" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient><mask id="m"><rect width="128" height="512" fill="url(#h)"/></mask></defs><rect width="128" height="512" fill="url(#v)" mask="url(#m)"/>')
svg('Dust',128,128,'0 0 128 128','<defs><filter id="b" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="7"/></filter></defs><path d="M30 84C14 82 14 60 32 58C32 38 56 32 66 46C76 30 104 36 100 58C116 60 116 84 98 86C80 94 48 94 30 84Z" fill="#E2CDA8" filter="url(#b)"/>')
# 새로 온 작물 위에 뜨는 말풍선
svg('Badge',360,170,'0 0 180 85',f'<path d="M14 6H166Q176 6 176 16V52Q176 62 166 62H104L90 78L76 62H14Q4 62 4 52V16Q4 6 14 6Z" fill="#F5C542" stroke="#222" stroke-width="4" stroke-linejoin="round"/><text x="90" y="44" text-anchor="middle" {F} font-weight="900" font-size="27" fill="#222">방금 도착!</text>')

browser = next((p for p in map(Path, (
    r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
    r'C:\Program Files\Microsoft\Edge\Application\msedge.exe',
    r'C:\Program Files\Google\Chrome\Application\chrome.exe')) if p.exists()), None)
if not browser: sys.exit('Edge 또는 Chrome 이 필요하다')
names = sys.argv[1:] or list(out)
if unknown := set(names) - set(out): sys.exit(f'없는 이름: {unknown}. 가능한 이름: {list(out)}')

with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
    for n in names:
        w, h, markup = out[n]
        page, shot, png = Path(tmp, f'{n}.html'), Path(tmp, f'{n}.png'), ART / FOLDER[n] / f'{n}.png'
        page.write_text(f'<!DOCTYPE html><meta charset=utf-8><style>html,body{{margin:0;background:transparent}}svg{{display:block}}</style>{markup}', encoding='utf-8')
        subprocess.run([browser, '--headless', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
                        '--default-background-color=00000000', f'--user-data-dir={tmp}/profile',
                        f'--window-size={w},{h}', f'--screenshot={shot}', page.as_uri()], capture_output=True, timeout=60)
        if not shot.exists(): sys.exit(f'{n}: 그려지지 않았다')
        # 같은 그림이면 건드리지 않는다. 수정 시각만 바뀌어도 깃 프로그램과 유니티가 바뀐 파일로 본다.
        changed = not png.exists() or png.read_bytes() != shot.read_bytes()
        if changed: png.write_bytes(shot.read_bytes())
        print(f'{png.relative_to(ART)}  {w}x{h}  {"저장" if changed else "그대로"}')
