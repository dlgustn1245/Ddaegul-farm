#!/usr/bin/env bash
# OCI 배포. 새로 만든 Ubuntu 서버에서 실행하며, 다시 실행하면 업데이트가 된다.
#
# 먼저 할 일
#   1. OCI 인스턴스: Ubuntu 24.04, 공용 IP. 무료 형태 중 VM.Standard.A1.Flex(1 OCPU, 2GB)로 운영 중이고 E2.1.Micro도 된다.
#   2. OCI 보안 목록 수신 규칙: 0.0.0.0/0 에서 TCP 80, 443
#   3. 도메인 DNS: A 레코드를 공용 IP로
#
# PC의 저장소 루트에서
#   ssh ubuntu@<IP> "mkdir -p farm"
#   scp -r server/server.js server/package.json server/public server/deploy.sh ubuntu@<IP>:farm/
#   ssh ubuntu@<IP> "sudo bash farm/deploy.sh <도메인>"
set -euo pipefail

DOMAIN=${1:-}
[[ $DOMAIN =~ ^([a-z0-9-]+\.)+[a-z]{2,}$ ]] || { echo "사용법: sudo bash deploy.sh farm.example.com (https:// 없이, 소문자)"; exit 1; }
[[ $EUID -eq 0 ]] || { echo "sudo 로 실행하세요."; exit 1; }

FROM=$(cd "$(dirname "$0")" && pwd)
APP=/opt/ddaegul-farm
KEY=/etc/ddaegul-farm.env
UNIT=/etc/systemd/system/ddaegul-farm.service

# 이미 다른 사이트가 돌고 있는 서버라면 아래에서 Caddyfile 을 덮어써 그 사이트가 죽는다.
if [[ ! -f $UNIT ]] && ss -ltnH | grep -qE ':(80|443)\s'; then
  echo "80 또는 443 포트를 이미 다른 프로그램이 쓰고 있어 중단합니다."; exit 1
fi

cat > "$UNIT" <<EOF
[Unit]
Description=Ddaegul farm
After=network.target

[Service]
WorkingDirectory=$APP
ExecStart=/usr/bin/node server.js
Environment=HOST=127.0.0.1 PORT=3000 DATA_DIR=/var/lib/ddaegul-farm
EnvironmentFile=$KEY
DynamicUser=yes
StateDirectory=ddaegul-farm
Restart=always

[Install]
WantedBy=multi-user.target
EOF

# 관리자 키는 서버에서 처음 한 번만 만든다.
[[ -s $KEY ]] || (umask 077; echo "ADMIN_KEY=$(openssl rand -hex 24)" > "$KEY")

export DEBIAN_FRONTEND=noninteractive
curl -fsSL https://deb.nodesource.com/gpgkey/nodesource.gpg.key -o /usr/share/keyrings/nodesource.asc
echo "deb [signed-by=/usr/share/keyrings/nodesource.asc] https://deb.nodesource.com/node_24.x nodistro main" > /etc/apt/sources.list.d/nodesource.list
apt-get update -q
apt-get install -yq nodejs caddy iptables-persistent

mkdir -p "$APP"
cp -r "$FROM/server.js" "$FROM/package.json" "$FROM/public" "$APP/"
echo "$DOMAIN {
	reverse_proxy 127.0.0.1:3000
}" > /etc/caddy/Caddyfile

# OCI 의 Ubuntu 이미지는 보안 목록과 별개로 서버 안에서도 22번 외의 포트를 막아 둔다.
for port in 80 443; do
  iptables -C INPUT -p tcp --dport $port -j ACCEPT 2>/dev/null || iptables -I INPUT -p tcp --dport $port -j ACCEPT
done
netfilter-persistent save

systemctl daemon-reload
systemctl enable ddaegul-farm caddy
systemctl restart ddaegul-farm caddy

curl -fsS --retry 10 --retry-all-errors --retry-delay 1 http://127.0.0.1:3000/drawings > /dev/null
echo "서버 실행됨. https 인증서를 기다립니다 (최대 2분)."
# 인증서는 외부에서 이 서버의 80·443 포트로 접속돼야 발급되므로, 성공하면 DNS와 포트도 열린 것이다.
if curl -fsS --retry 24 --retry-all-errors --retry-delay 5 --resolve "$DOMAIN:443:127.0.0.1" "https://$DOMAIN/drawings" > /dev/null 2>&1; then
  echo "완료: https://$DOMAIN"
  echo "관리자 키 보기: sudo cat $KEY"
else
  echo "https 인증서를 받지 못했습니다. DNS A 레코드와 OCI 보안 목록의 80·443 을 확인하세요."
  echo "자세한 원인: sudo journalctl -u caddy -n 30"
  exit 1
fi
