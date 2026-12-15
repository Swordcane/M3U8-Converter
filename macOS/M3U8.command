#!/bin/bash
set -euo pipefail
echo "M3U8 Converter 1.0.2"
cd "$(dirname "$0")"
case "$(uname -m)" in
 arm64) arch=arm64; hash=8923876afa8db5585022d7860ec7e589af192f441c56793971276d450ed3bbfa ;;
 x86_64) arch=x64; hash=929b375c1182d956c51f7ac25e0b2b0411fb01f6f407aa15c9758efeb4242106 ;;
 *) exit 1 ;;
esac
fail(){ osascript -e 'display alert "轉換未完成" message "請檢查播放清單、分段、引擎執行權限及儲存位置，並確認檔名未被占用。"' ; exit 1; }
engine="./tools/ffmpeg-$arch"
if [[ ! -x "$engine" ]]; then
 echo "首次使用，正在下載並驗證 FFmpeg…"
 mkdir -p tools || fail
 cache=$(mktemp -d ./tools/setup.XXXXXXXX) || fail
 trap 'rm -f "$cache/download.gz" "$cache/engine"; rmdir "$cache"' EXIT
 curl -fLsS --proto '=https' --proto-redir '=https' --max-time 300 "https://github.com/eugeneware/ffmpeg-static/releases/download/b6.1.1/ffmpeg-darwin-$arch.gz" -o "$cache/download.gz" || fail
 echo "$hash  $cache/download.gz" | shasum -a 256 -c - || fail
 gzip -dc "$cache/download.gz" > "$cache/engine" || fail
 chmod 755 "$cache/engine"
 mv "$cache/engine" "$engine"
 rm -f "$cache/download.gz"
 rmdir "$cache"
 trap - EXIT
fi
kind=$(osascript -e 'button returned of (display dialog "選擇 M3U8 來源" buttons {"取消", "本機檔案", "貼上網址"} default button 3 cancel button 1)') || exit 0
protocols=http,https,tcp,tls,crypto
if [[ "$kind" == 本機檔案 ]]; then
 src=$(osascript -e 'POSIX path of (choose file with prompt "選擇 .m3u8 播放清單")') || exit 0
 protocols=file,$protocols
else
 src=$(osascript -e 'text returned of (display dialog "貼上 HTTP 或 HTTPS 播放清單網址" default answer "")') || exit 0
 case "$src" in https://*|http://*) ;; *) fail ;; esac
fi
mode=$(osascript -e 'button returned of (display dialog "原始畫質直接封裝，相容模式轉成 H.264 / AAC。" buttons {"取消", "相容模式", "原始畫質"} default button 3 cancel button 1)') || exit 0
audio=(-af aresample=async=1:min_hard_comp=0.01 -c:a aac -b:a 160k)
opts=(-c copy)
if [[ "$mode" == 相容模式 ]]; then
 opts=(-c:v libx264 -vf 'scale=ceil(iw/2)*2:ceil(ih/2)*2' -pix_fmt yuv420p -preset veryfast -crf 20 "${audio[@]}")
fi
out=$(osascript -e 'POSIX path of (choose file name with prompt "另存新檔，請使用未占用的檔名" default name "影片.mp4")') || exit 0
case "$out" in *.[mM][pP]4) ;; *) out="$out.mp4" ;; esac
[[ ! -e "$out" && ! -L "$out" ]] || fail
tmp=$(mktemp -d "$(dirname "$out")/.m3u8.XXXXXXXX") || fail
trap 'rm -f "$tmp/movie.mp4" "$tmp/errors"; rmdir "$tmp"' EXIT
trap 'exit 130' INT TERM
echo "轉換中，按 Control+C 取消。"
convert_video(){
 "$engine" -nostdin -hide_banner -loglevel error -stats -n -xerror -protocol_whitelist "$protocols" -rw_timeout 20000000 -f hls -i "$src" -map '0:v:0?' -map '0:a:0?' -map_metadata -1 "${opts[@]}" -movflags +faststart "$tmp/movie.mp4" 2>&1 | tee "$tmp/errors" >&2
}
if ! convert_video; then
 if [[ "$kind" == 本機檔案 && "$mode" == 原始畫質 ]] && grep -Fq 'Non-monotonic DTS in output stream 0:1' "$tmp/errors"; then
  echo "正在修復音訊時間戳，保留原始影像。"
  rm -f "$tmp/movie.mp4"
  opts=(-c:v copy "${audio[@]}")
  convert_video || fail
 else
  fail
 fi
fi
mv -n "$tmp/movie.mp4" "$out" || fail
[[ ! -e "$tmp/movie.mp4" ]] || fail
echo "轉換完成"
if osascript -e 'display dialog "轉換完成" buttons {"關閉", "開啟資料夾"} default button 2 cancel button 1' >/dev/null 2>&1; then
 open "$(dirname "$out")"
fi
