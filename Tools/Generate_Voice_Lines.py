"""Make the characters' voice files with Azure Speech.

Reads Docs/Voices/Voice_Lines.tsv (key, voice, text; collected by the Editor while playing) and
writes Assets/_CircuiTrain/Resources/Voices/<key>.mp3 for every line that has no file yet.
The key is FNV-1a 64 of "voice|text", the same as VoiceOver.Key in the game.

The Azure key and region come from the AZURE_SPEECH_KEY and AZURE_SPEECH_REGION environment
variables (set with setx). They are never printed or saved anywhere else.

    python Tools/Generate_Voice_Lines.py            make the missing files
    python Tools/Generate_Voice_Lines.py --only madame,revvy
    python Tools/Generate_Voice_Lines.py --redo ohmar   make that voice's files again
"""
import argparse
import os
import re
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]
LINES = ROOT / "Docs/Voices/Voice_Lines.tsv"
DEST = ROOT / "Assets/_CircuiTrain/Resources/Voices"

# Each voice: the Azure voice, the language it speaks in, its style, speed, pitch and the pause
# between sentences. The owner chose each one from samples on 2026-10-27.
CAST = {
    "ohmar":     dict(voice="en-US-DavisMultilingualNeural", lang="en-PH", rate="-26%", pitch="-2%", pause=500),
    "guide":     dict(voice="en-PH-RosaNeural", rate="-5%"),
    "kuryenta":  dict(voice="fil-PH-BlessicaNeural", rate="-5%", pitch="-4%"),
    "amparo":    dict(voice="en-US-EmmaMultilingualNeural", lang="en-PH", rate="-5%"),
    "jouel":     dict(voice="en-PH-JamesNeural", pitch="+3%"),
    "volt":      dict(voice="fil-PH-AngeloNeural", rate="-5%"),
    "madame":    dict(voice="en-US-JennyNeural", style="excited", degree="0.8", rate="-4%", pitch="+16%"),
    "revvy":     dict(voice="en-US-TonyNeural", style="cheerful", degree="1.5", rate="+10%", pitch="+15%"),
    "floater":   dict(voice="en-US-JennyNeural", style="whispering", degree="1.5", rate="-25%", pitch="-15%"),
    "overload":  dict(voice="en-US-TonyNeural", style="angry", degree="1.5", rate="-15%", pitch="-30%"),
    "archibald": dict(voice="en-US-AndrewMultilingualNeural", lang="en-GB", rate="-8%", pitch="+8%", pause=350),
}

# What the screen shows that a voice should say differently.
SPOKEN = [
    (r"\s*\((?:\d(?:\s*[–-]\s*\d)?|Space|Esc|right click)\)", ""),  # key hints like "(4)"
    (r"\s*\([^()]*(?:click|press|Click|Press)[^()]*\)", ""),  # mouse and keyboard hints
    (r"Ω \(ohms\)", "ohms"), (r"VΩ", "V ohm"),
    (r"✕", "cross"), (r"○", "circle"), (r"□", "square"), (r"△", "triangle"),
    (r"(\d)\s*Ω", r"\1 ohms"), (r"Ω", "ohms"),
    (r"\bV~", "volts AC"), (r"\bA~", "amps AC"),
    (r"(\d)\s*mm²", r"\1 square millimetres"),
    (r"(\d)\s*V\b", r"\1 volts"), (r"(\d)\s*A\b", r"\1 amps"),
    (r"\bOL\b", "O L"), (r"·", ","), (r"→", " then "), (r"≈", "about "),
]


def credentials():
    key = os.environ.get("AZURE_SPEECH_KEY", "").strip()
    region = os.environ.get("AZURE_SPEECH_REGION", "").strip()
    if (not key or not region) and sys.platform == "win32":
        # setx writes the user's environment; a shell opened before it does not see it yet.
        import winreg
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as env:
            key = key or winreg.QueryValueEx(env, "AZURE_SPEECH_KEY")[0].strip()
            region = region or winreg.QueryValueEx(env, "AZURE_SPEECH_REGION")[0].strip()
    if not key or not region:
        sys.exit("Set AZURE_SPEECH_KEY and AZURE_SPEECH_REGION first (setx).")
    return key, region


def spoken(text):
    for pattern, sub in SPOKEN:
        text = re.sub(pattern, sub, text)
    return re.sub(r"\s+", " ", text).strip()


def ssml(voice, text):
    cast = CAST[voice]
    sentences = re.split(r"(?<=[.!?])\s+", spoken(text))
    pause = cast.get("pause")
    joiner = f"<break time='{pause}ms'/>" if pause else " "
    body = joiner.join(escape(s) for s in sentences if s)
    body = f"<prosody rate='{cast.get('rate', '0%')}' pitch='{cast.get('pitch', '0%')}'>{body}</prosody>"
    if "style" in cast:
        body = f"<mstts:express-as style='{cast['style']}' styledegree='{cast.get('degree', '1')}'>{body}</mstts:express-as>"
    if "lang" in cast:
        body = f"<lang xml:lang='{cast['lang']}'>{body}</lang>"
    locale = cast.get("lang") or "-".join(cast["voice"].split("-")[:2])
    return (f"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xmlns:mstts='https://www.w3.org/2001/mstts' "
            f"xml:lang='{locale}'><voice name='{cast['voice']}'>{body}</voice></speak>")


def synthesize(key, region, document):
    request = urllib.request.Request(
        f"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1", data=document.encode("utf-8"),
        headers={"Ocp-Apim-Subscription-Key": key, "Content-Type": "application/ssml+xml",
                 "X-Microsoft-OutputFormat": "audio-24khz-48kbitrate-mono-mp3", "User-Agent": "circuitrain-voices"})
    for attempt in range(8):
        try:
            return urllib.request.urlopen(request, timeout=60).read()
        except urllib.error.HTTPError as error:
            # The free tier allows only so many requests a minute: wait and try again.
            if error.code in (429, 500, 503) and attempt < 7:
                time.sleep(min(60, 4 * 2 ** attempt))
                continue
            raise


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", help="comma-separated voices to make")
    parser.add_argument("--redo", help="comma-separated voices to make again")
    args = parser.parse_args()
    # The lines hold symbols like Ω that the Windows console cannot print otherwise.
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    only = set(args.only.split(",")) if args.only else None
    redo = set(args.redo.split(",")) if args.redo else set()

    rows = [row.split("\t") for row in LINES.read_text(encoding="utf-8").splitlines() if row.strip()]
    key, region = credentials()
    DEST.mkdir(parents=True, exist_ok=True)
    made = skipped = 0
    for line_key, voice, text in rows:
        if voice not in CAST or (only and voice not in only):
            continue
        target = DEST / f"{line_key}.mp3"
        if target.exists() and voice not in redo:
            skipped += 1
            continue
        target.write_bytes(synthesize(key, region, ssml(voice, text)))
        made += 1
        print(f"{voice:10} {text[:70]}")
    print(f"made {made}, already there {skipped}")


if __name__ == "__main__":
    main()
