#!/usr/bin/env bash
# Quarter Mile Ladder for Bazzite, SteamOS and other Linux systems.
# The game is a Windows program, so this sets it up to run through Proton with umu-launcher.
#   install.sh            install the game, or update it
#   install.sh --play     start it (what the shortcuts do)
#   install.sh --remove   take it off again; your career is kept
# Nothing here needs the administrator password.
set -euo pipefail

REPO="${QML_TEST_REPO:-https://github.com/Goilath-Grouper/QuarterMileLadder-Game}"
UMU="${QML_TEST_UMU:-https://github.com/Open-Wine-Components/umu-launcher}"
TITLE="Quarter Mile Ladder"
ROOT="${QML_HOME:-$HOME/Games/quarter-mile-ladder}"
GAME="$ROOT/game" PREFIX="$ROOT/proton" TOOLS="$ROOT/tools" WORK="$ROOT/download"
MENU="${XDG_DATA_HOME:-$HOME/.local/share}/applications/quarter-mile-ladder.desktop"

say() { printf '%s\n' "$*"; }
ask_gui() { # a yes or no question in a window, if there is a way to show one
	if command -v kdialog >/dev/null; then kdialog --title "$TITLE" --yesno "$1"
	elif command -v zenity >/dev/null; then zenity --question --title "$TITLE" --text "$1"
	else return 1; fi
}
trouble() {
	say "PROBLEM: $*" >&2
	if [ -n "${QML_WINDOW:-}" ]; then
		if command -v kdialog >/dev/null; then kdialog --title "$TITLE" --error "$*" || true
		elif command -v zenity >/dev/null; then zenity --error --title "$TITLE" --text "$*" || true; fi
	fi
	exit 1
}
fetch() { curl -fL --retry 3 --connect-timeout 20 "$@"; }
value() { grep -oE "\"$1\"[[:space:]]*:[[:space:]]*\"?$2\"?[[:space:]]*[,}]" "$WORK/latest.json" | head -n 1 | sed -E 's/^"[^"]*"[[:space:]]*:[[:space:]]*"?//; s/"?[[:space:]]*[,}]$//'; }
mine() { [ ! -f "$GAME/QuarterMileLadder/Version.txt" ] || tr -d '\r\n ' < "$GAME/QuarterMileLadder/Version.txt"; }
newer() { [ "$1" != "$2" ] && [ "$(printf '%s\n%s\n' "$1" "$2" | sort -V | tail -n 1)" = "$1" ]; }

look_up() { # what the download page offers
	mkdir -p "$WORK"
	fetch -s -o "$WORK/latest.json" "$REPO/releases/latest/download/latest.json" || return 1
	VERSION="$(value version '[0-9]+\.[0-9]+\.[0-9]+')" FILE="$(value file '[A-Za-z0-9._-]+\.zip')" SUM="$(value sha256 '[0-9a-fA-F]{64}')" SIZE="$(value size '[0-9]{1,15}')"
	[ -n "$VERSION" ] && [ -n "$FILE" ] && [ -n "$SUM" ] && [ -n "$SIZE" ]
}

unpack() { # zip, folder
	if command -v unzip >/dev/null; then unzip -q "$1" -d "$2"
	elif command -v bsdtar >/dev/null; then mkdir -p "$2" && bsdtar -xf "$1" -C "$2"
	else python3 -c 'import sys, zipfile; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])' "$1" "$2"; fi
}

get_game() {
	look_up || trouble "Couldn't read the download page. Check your connection and try again. If the game was only just posted, wait a few minutes."
	if [ "$(mine)" = "$VERSION" ]; then say "Version $VERSION is already here."; return; fi
	local free; free="$(df -Pk "$ROOT" | awk 'NR == 2 { print $4 }')"
	[ "$free" -gt $(( SIZE / 1024 * 4 )) ] || trouble "There isn't enough free space in $ROOT."
	say "Downloading version $VERSION ($(( SIZE / 1000000 )) MB)..."
	fetch -# -o "$WORK/game.zip" "$REPO/releases/download/v$VERSION/$FILE" || trouble "The download stopped. Run this again to retry."
	[ "$(sha256sum "$WORK/game.zip" | cut -d ' ' -f 1)" = "$(printf %s "$SUM" | tr 'A-F' 'a-f')" ] || trouble "The download arrived damaged, so nothing was changed. Run this again."
	say "Unpacking..."
	rm -rf "$WORK/new"; unpack "$WORK/game.zip" "$WORK/new" || trouble "The download couldn't be unpacked."
	local exe; exe="$(find "$WORK/new" -maxdepth 3 -name QuarterMileLadder.exe -not -path '*/Binaries/*' | head -n 1)"
	[ -n "$exe" ] || trouble "The download doesn't have the game in it."
	rm -rf "$ROOT/old"; [ ! -d "$GAME" ] || mv "$GAME" "$ROOT/old"
	mv "$(dirname "$exe")" "$GAME" || { [ ! -d "$ROOT/old" ] || mv "$ROOT/old" "$GAME"; trouble "The new version couldn't be put in place, so the old one stays."; }
	rm -rf "$ROOT/old" "$WORK"
	say "Version $VERSION is in place."
}

find_umu() { # Bazzite comes with it; anywhere else a copy goes in the game's own folder
	UMU_RUN="$(command -v umu-run || true)"
	[ -n "$UMU_RUN" ] || UMU_RUN="$(find "$TOOLS" -name umu-run -type f 2>/dev/null | head -n 1)"
}
get_umu() {
	find_umu; [ -z "$UMU_RUN" ] || return 0
	command -v python3 >/dev/null || trouble "This system has neither umu-launcher nor Python 3. Install umu-launcher and run this again."
	say "Getting umu-launcher, which runs the game through Proton..."
	local tag; tag="$(curl -fsSLI --connect-timeout 20 -o /dev/null -w '%{url_effective}' "$UMU/releases/latest" | sed 's#.*/##')"
	mkdir -p "$TOOLS"
	fetch -s -o "$TOOLS/umu.tar" "$UMU/releases/download/$tag/umu-launcher-$tag-zipapp.tar" && tar -xf "$TOOLS/umu.tar" -C "$TOOLS" || trouble "umu-launcher couldn't be downloaded. Install it from your software store or $UMU and run this again."
	rm -f "$TOOLS/umu.tar"; find_umu; [ -n "$UMU_RUN" ] || trouble "umu-launcher couldn't be set up. Install it from $UMU and run this again."
	chmod +x "$UMU_RUN"
}

keep_saves() { # the career belongs in your own Documents, not deep inside Proton's folders
	local docs="$PREFIX/drive_c/users/steamuser/Documents" home; home="$(xdg-user-dir DOCUMENTS 2>/dev/null || true)"
	{ [ -n "$home" ] && [ "$home" != "$HOME" ]; } || home="$HOME/Documents"
	local inside="$docs/$TITLE" outside="$home/$TITLE"
	[ -d "$docs" ] && [ ! -L "$docs" ] && [ ! -L "$inside" ] || return 0
	mkdir -p "$outside"
	if [ -d "$inside" ]; then
		cp -an "$inside/." "$outside/" 2>/dev/null || return 0
		rm -rf "$inside.before"; mv "$inside" "$inside.before"
	fi
	ln -s "$outside" "$inside"
}

shortcuts() {
	cp -f "$SELF" "$ROOT/quarter-mile-ladder.sh"; chmod +x "$ROOT/quarter-mile-ladder.sh"
	[ -f "$ROOT/icon.png" ] || fetch -s -o "$ROOT/icon.png" "$REPO/raw/main/Linux/icon.png" || true
	mkdir -p "$(dirname "$MENU")"
	cat > "$MENU" <<EOF
[Desktop Entry]
Type=Application
Name=$TITLE
Comment=Drag racing, from the bottom of the ladder up
Exec="$ROOT/quarter-mile-ladder.sh" --play
Icon=$ROOT/icon.png
Path=$ROOT
Categories=Game;
Terminal=false
EOF
	chmod +x "$MENU"
	command -v update-desktop-database >/dev/null && update-desktop-database "$(dirname "$MENU")" >/dev/null 2>&1 || true
	if [ ! -f "$ROOT/in-steam" ] && command -v steamos-add-to-steam >/dev/null; then
		steamos-add-to-steam "$MENU" >/dev/null 2>&1 && touch "$ROOT/in-steam" && say "Added to your Steam library, so it shows up in Gaming Mode." || true
	fi
}

install_all() {
	[ "$(uname -m)" = x86_64 ] || trouble "The game needs a 64-bit Intel or AMD processor."
	[ "$(id -u)" != 0 ] || trouble "Run this as yourself, without sudo."
	mkdir -p "$ROOT"
	get_game; get_umu; shortcuts
}

play() {
	export QML_WINDOW=1
	[ -f "$GAME/QuarterMileLadder.exe" ] || install_all
	local wanted="$GAME/QuarterMileLadder/update-wanted.txt"
	if [ ! -f "$wanted" ] && look_up 2>/dev/null && newer "$VERSION" "$(mine)" && ask_gui "Version $VERSION is out. Update now?"; then touch "$wanted"; fi
	rm -rf "$WORK"
	while :; do
		if [ -f "$wanted" ]; then rm -f "$wanted"; get_game; fi
		get_umu; keep_saves
		export WINEPREFIX="$PREFIX" GAMEID="${GAMEID:-umu-default}" PROTONPATH="${PROTONPATH:-GE-Proton}" QML_LINUX=1
		mkdir -p "$PREFIX"
		"$UMU_RUN" "$GAME/QuarterMileLadder.exe" "$@" || say "The game closed with an error ($?)."
		keep_saves
		[ -f "$wanted" ] || break # the game leaves this file behind when you press Install under Updates
	done
}

remove() {
	keep_saves
	local saves="$PREFIX/drive_c/users/steamuser/Documents/$TITLE"
	[ ! -d "$saves" ] || [ -L "$saves" ] || trouble "Your career couldn't be moved out of $saves, so nothing was removed."
	rm -rf "$GAME" "$PREFIX" "$TOOLS" "$WORK" "$ROOT/old" "$ROOT/icon.png" "$ROOT/in-steam" "$ROOT/quarter-mile-ladder.sh"; rm -f "$MENU"; rmdir "$ROOT" 2>/dev/null || true
	say "$TITLE is gone. Your career is still in Documents/$TITLE. If it is in your Steam library, remove it there too."
}

main() {
	SELF="$(readlink -f "$0" 2>/dev/null || true)"
	if [ ! -f "$SELF" ] || ! grep -q 'Quarter Mile Ladder for Bazzite' "$SELF" 2>/dev/null; then # started straight from the web
		SELF="$(mktemp)"; fetch -s -o "$SELF" "$REPO/raw/main/Linux/install.sh" || trouble "Couldn't download the installer."
	fi
	case "${1:-}" in
	--play) shift; play "$@" ;;
	--remove) remove ;;
	'') install_all; say ""; say "Done. $TITLE is in your app menu under Games. The first start takes a few minutes while Proton is set up." ;;
	*) say "Use install.sh, install.sh --play or install.sh --remove."; exit 2 ;;
	esac
}
main "$@"
