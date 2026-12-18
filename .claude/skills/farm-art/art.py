"""유니티 화면 그림을 SVG로 그려 Assets/03_Resources 에 PNG로 저장한다.

python art.py                 전부
python art.py Cloud_1 Field   이름을 준 것만
"""
import math, random, subprocess, sys, tempfile
from pathlib import Path

ART = Path(__file__).resolve().parents[3] / 'Assets/03_Resources'
FOLDER = {'Background': 'Background', 'Field': 'Background', 'Cloud_1': 'Background', 'Cloud_2': 'Background',
          'Shadow': 'Crops', 'DirtMound': 'Crops', 'DirtClod': 'Crops',
          'Sample_Potato_A': 'Crops/Sample', 'Sample_Potato_B': 'Crops/Sample', 'Sample_SweetPotato': 'Crops/Sample',
          'TitleLogo': 'UI', 'QrPanel': 'UI', 'Qr': 'UI', 'QrCaption': 'UI',
          'Glow': 'Effects', 'Ring': 'Effects', 'Sparkle': 'Effects', 'Beam': 'Effects', 'Dust': 'Effects',
          'Flowers': 'Effects', 'Badge': 'Effects'}
R=random.Random(7)  # 고정값이라 다시 실행해도 같은 그림이 나온다
out={}
def svg(name,w,h,vb,body): out[name]=(w,h,f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{vb}">{body}</svg>')

# ---------- 하늘 + 원경 (1920x1080 고정 이미지)
def hill(base,amp,step,fill,seed):
    r=random.Random(seed); pts=[(x,base-amp*r.uniform(.25,1)) for x in range(-step,1920+2*step,step)]
    d=f'M{pts[0][0]} {pts[0][1]:.0f}'
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]): d+=f'C{x0+step*.5:.0f} {y0:.0f} {x1-step*.5:.0f} {y1:.0f} {x1} {y1:.0f}'
    return f'<path d="{d}V700H-400Z" fill="{fill}"/>'
def tree(x,y,s,c1,c2):
    return (f'<g transform="translate({x} {y}) scale({s})"><rect x="-3" y="-14" width="6" height="18" fill="#7A6248"/>'
            f'<path d="M0-74C20-74 26-58 24-48C34-42 32-20 14-16C4-12-6-12-14-16C-32-20-34-42-24-48C-26-58-20-74 0-74Z" fill="{c1}"/>'
            f'<path d="M-6-62C-18-58-20-44-16-36C-8-44-6-52-6-62Z" fill="{c2}"/></g>')
bg='''<defs><linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#A9D8E6"/><stop offset=".3" stop-color="#CDE9E6"/><stop offset=".5" stop-color="#F8F0D6"/></linearGradient></defs>
<rect width="1920" height="1080" fill="url(#s)"/>'''
bg+=hill(440,120,320,'#C9DCC0',3)+hill(475,95,240,'#AECB9C',11)
for x in (250,310,352,1010,1058,1530,1600,1634,1690): bg+=tree(x,462+R.randint(-4,8),R.uniform(.55,.85),'#86AE74','#9BC088')
bg+=hill(512,55,380,'#93B97C',21)
# 헛간
bg+='''<g transform="translate(1235 404)"><path d="M0 46L52 8L104 46V104H0Z" fill="#D9775B"/><path d="M-10 50L52 2L114 50L106 58L52 16L-2 58Z" fill="#8C4A3A"/><rect x="34" y="60" width="36" height="44" fill="#F3E3C8"/><path d="M34 60L70 104M70 60L34 104" stroke="#D9775B" stroke-width="4"/><circle cx="52" cy="38" r="7" fill="#F3E3C8"/></g>'''
# 울타리
bg+='<g fill="#E9D9B8">'+''.join(f'<path d="M{x} 528V480L{x+6} 473L{x+12} 480V528Z"/>' for x in range(-10,760,58))+'<rect x="-10" y="487" width="764" height="7"/><rect x="-10" y="505" width="764" height="7"/></g>'
svg('Background',1920,1080,'0 0 1920 1080',bg)

# ---------- 밭 (위 60px 는 잎이 삐져나오는 여백)
def ridge(y,amp,ph): 
    return 'M0 %.1f'%(y+amp*math.sin(ph))+''.join(f'L{x} {y+amp*math.sin(ph+x/ (90+amp*14))+amp*.5*math.sin(ph*2+x/37):.1f}' for x in range(24,1945,24))
f='''<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#C29A6C"/><stop offset="1" stop-color="#A2744B"/></linearGradient><linearGradient id="k" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7C5230" stop-opacity=".5"/><stop offset="1" stop-color="#7C5230" stop-opacity="0"/></linearGradient></defs>'''
f+=f'<path d="{ridge(62,2,1)}V620H0Z" fill="url(#g)"/>'
ys=[60+560*(t/9)**1.45 for t in range(1,9)]
for i,y in enumerate(ys):
    a=2+i*.9; th=8+i*5.5
    f+=f'<path d="{ridge(y,a,i*1.7)}V{y+th*1.5:.0f}H0Z" fill="url(#k)"/>'
    f+=f'<path d="{ridge(y-3-i*.6,a,i*1.7)}" fill="none" stroke="#DDB98B" stroke-width="{2+i*.7:.1f}" opacity=".5"/>'
for _ in range(150):
    t=R.random()**.8; y=80+530*t; x=R.uniform(0,1920); r=1.5+6*t*R.uniform(.4,1)
    f+=f'<ellipse cx="{x:.0f}" cy="{y:.0f}" rx="{r*1.5:.1f}" ry="{r:.1f}" fill="{R.choice(["#7E5535","#D3AC7D","#8F6440"])}" opacity=".55"/>'
def sprout(x,y,s):
    g=''
    for a,l,c in ((-62,30,'#5E9150'),(58,31,'#5E9150'),(-30,40,'#74A862'),(28,41,'#74A862'),(-2,46,'#8ABD74')):
        g+=f'<path transform="rotate({a+R.randint(-6,6)})" d="M0 2C-11-{l*.45:.0f}-9-{l*.8:.0f} 0-{l}C9-{l*.8:.0f} 11-{l*.45:.0f} 0 2Z" fill="{c}"/>'
    return f'<g transform="translate({x} {y}) scale({s:.2f})">{g}</g>'
x=12
while x<1920: f+=sprout(x,70+R.randint(-3,4),R.uniform(.75,1.15)); x+=R.randint(44,72)
svg('Field',1920,620,'0 0 1920 620',f)

# ---------- 구름
svg('Cloud_1',520,180,'0 0 260 90','<path d="M38 82C8 82 2 56 26 48C24 28 50 18 66 30C78 4 122 0 136 24C156 10 188 18 190 42C214 34 236 48 230 64C232 76 218 82 206 82Z" fill="#fff"/><path d="M38 82C20 82 10 72 12 62C40 74 190 78 230 62C234 76 218 82 206 82Z" fill="#DCEBEE"/>')
svg('Cloud_2',440,160,'0 0 220 80','<path d="M30 74C6 74 4 50 26 46C30 24 62 18 76 34C92 10 132 14 138 38C158 28 184 38 180 54C202 54 204 74 184 74Z" fill="#fff"/><path d="M30 74C16 74 10 66 12 58C50 68 150 70 196 60C200 70 194 74 184 74Z" fill="#DCEBEE"/>')

# ---------- 작물 예시: 폰이 보내는 그림과 같은 크기·같은 모양
PO='M40 85C35 45 80 25 120 32C165 38 185 70 172 105C160 138 110 148 75 138C52 131 43 112 40 85Z'
SW='M10 66C40 24 110 14 160 32C195 44 222 56 232 64C215 82 185 102 140 108C90 114 40 100 10 66Z'
L='stroke-linecap="round" stroke-linejoin="round" fill="none"'
def crop(name,shape,fill,w,h,vb,ink): svg(name,w,h,vb,f'<clipPath id="c"><path d="{shape}"/></clipPath><path d="{shape}" fill="{fill}"/><g clip-path="url(#c)" {L}>{ink}</g><path d="{shape}" fill="none" stroke="#222" stroke-width="3" stroke-linejoin="round"/>')
crop('Sample_Potato_A',PO,'#F3EEE2',725,600,'35 26 145 120','''<path d="M82 72c2-6 8-6 10 0M122 68c2-6 8-6 10 0" stroke="#2F6FDE" stroke-width="5"/><path d="M88 100c10 12 28 12 38-2" stroke="#E5484D" stroke-width="5"/><path d="M60 92c4-3 8 3 12 0M142 92c4-3 8 3 12 0" stroke="#E5484D" stroke-width="4"/><path d="M96 44l6-8 6 8 6-8 6 8" stroke="#3E9B4F" stroke-width="5"/>''')
crop('Sample_Potato_B',PO,'#F3EEE2',725,600,'35 26 145 120','''<path d="M86 74h.1M128 72h.1" stroke="#222" stroke-width="10"/><path d="M98 98c5 6 14 6 20 0" stroke="#222" stroke-width="5"/><path d="M66 92h.1M150 90h.1" stroke="#F5C542" stroke-width="13"/><path d="M78 56c5-4 10-5 15-3M120 52c5-2 10-1 15 3" stroke="#222" stroke-width="4"/>''')
crop('Sample_SweetPotato',SW,'#EFE6EA',1160,490,'5 14 232 98','''<path d="M74 56c2-6 8-6 10 0M112 52c2-6 8-6 10 0" stroke="#222" stroke-width="5"/><path d="M82 76c8 9 24 9 32-2" stroke="#E5484D" stroke-width="5"/><path d="M150 44l8 36M168 46l7 34M186 52l5 24" stroke="#2F6FDE" stroke-width="6"/>''')

# ---------- 그림자, 흙더미, 흙 알갱이
svg('Shadow',256,64,'0 0 256 64','<defs><radialGradient id="r"><stop offset="0" stop-color="#3A2413" stop-opacity=".62"/><stop offset=".6" stop-color="#3A2413" stop-opacity=".38"/><stop offset="1" stop-color="#3A2413" stop-opacity="0"/></radialGradient></defs><ellipse cx="128" cy="32" rx="126" ry="31" fill="url(#r)"/>')
svg('DirtMound',400,140,'0 0 200 70','<path d="M4 54C10 40 26 42 34 32C44 20 58 28 70 20C84 12 104 14 114 20C128 16 142 22 150 32C166 32 190 42 196 54C190 68 150 69 100 69C50 69 12 68 4 54Z" fill="#7A5233"/><path d="M20 48C40 38 56 36 72 30C92 24 116 26 132 32C148 34 168 40 178 48C150 42 120 38 98 38C70 38 44 42 20 48Z" fill="#9A6C46"/><ellipse cx="52" cy="54" rx="9" ry="5" fill="#5F3E25"/><ellipse cx="128" cy="56" rx="11" ry="5" fill="#5F3E25"/><ellipse cx="92" cy="50" rx="6" ry="3.5" fill="#B88A5E"/><ellipse cx="158" cy="52" rx="6" ry="3.5" fill="#B88A5E"/>')
svg('DirtClod',64,64,'0 0 64 64','<path d="M10 34C8 18 24 6 38 10C54 12 60 28 54 42C48 56 26 60 16 50C12 46 11 40 10 34Z" fill="#7A5233"/><path d="M18 30C20 20 30 14 40 18C34 22 26 26 18 30Z" fill="#A97B52"/>')

# ---------- UI (글자는 이미지로 구워 폰트 에셋이 필요 없다)
F="font-family=\"'Noto Sans KR'\""
mini=lambda x,y,s,shape,fill,face,r:f'<g transform="translate({x} {y}) rotate({r}) scale({s})"><path d="{shape}" fill="{fill}" stroke="#222" stroke-width="7" stroke-linejoin="round"/><g {L} stroke="#222" stroke-width="7">{face}</g></g>'
svg('TitleLogo',840,200,'0 0 420 100',
  mini(-18,2,.56,PO,'#F3EEE2','<path d="M86 76h.1M128 74h.1" stroke-width="13"/><path d="M98 100c5 6 14 6 20 0"/>',-6)
  +f'<text x="92" y="67" {F} font-weight="900" font-size="44" letter-spacing="0" fill="#FFF9EA" stroke="#222" stroke-width="8" stroke-linejoin="round" paint-order="stroke">데굴데굴 감자밭</text>')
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
# 빈 땅을 누르면 피는 꽃. 파티클이 4칸 중 하나를 고르도록 한 장에 가로로 늘어놓는다.
def flower(x,petal,center,n=5):
    g=''.join(f'<ellipse cx="{x+64}" cy="34" rx="17" ry="27" fill="{petal}" transform="rotate({i*360/n:.0f} {x+64} 64)"/>' for i in range(n))
    return g+f'<circle cx="{x+64}" cy="64" r="15" fill="{center}"/><circle cx="{x+59}" cy="59" r="5" fill="#fff" opacity=".5"/>'
svg('Flowers',512,128,'0 0 512 128',flower(0,'#F49AC1','#F5C542')+flower(128,'#F5C542','#E8873A',6)+flower(256,'#FFFFFF','#F5C542')
  +'<g transform="translate(384 0)"><path d="M64 120V70" stroke="#5E9150" stroke-width="8" stroke-linecap="round"/><path d="M64 74C40 76 20 58 22 34C46 32 64 50 64 74Z" fill="#74A862"/><path d="M64 70C86 70 106 52 104 28C80 28 64 46 64 70Z" fill="#8ABD74"/></g>')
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
