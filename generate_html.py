#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# ==============================================================================
# ⚠️ NE PAS FORMATER CE FICHIER (Prettier, Black, etc.) — voir .prettierignore
# ==============================================================================
"""
Génère index.html + update.json. Design "Vercel-like" :
minimaliste, sobre, typographie système, bordures nettes, zéro néon.
"""

import json, os, re, html, sys
from datetime import datetime, timezone
from typing import Any, Dict, List, Optional

RELEASES_FILE = "releases.json"
OUT_HTML = "index.html"
OUT_JSON = "update.json"
REPO = "timeobonnin-prog/Installation-automatique-de-Birdnet-go"
UPSTREAM = "tphakala/birdnet-go"

# (asset, os_key, primary, titre, sous-titre, emoji)
ASSET_MAP = {
    "windows":     ("BirdNET-Go-Windows.exe",          "windows", True,  "Windows",            ".exe · x64",        "🪟"),
    "windows_zip": ("BirdNET-Go-Windows-Portable.zip", "windows", False, "Windows Portable",   ".zip · x64",        "📦"),
    "linux_x64":   ("BirdNET-Go-Linux-x64.deb",        "linux",   True,  "Linux x64",          ".deb · amd64",      "🐧"),
    "raspberry":   ("BirdNET-Go-RaspberryPi.deb",      "linux",   False, "Raspberry Pi",       ".deb · arm64",      "🍓"),
    "macos":       ("BirdNET-Go-macOS.pkg",            "macos",   True,  "macOS (ARM)",        ".pkg · arm64",      "🍎"),
}

def load_json(path: str) -> Optional[List[Dict[str, Any]]]:
    if not os.path.exists(path): return None
    try:
        with open(path, encoding="utf-8") as f:
            data = json.load(f)
            return data if isinstance(data, list) else data.get("releases", [])
    except Exception:
        return None

def find_asset(release: Dict[str, Any], name: str) -> Optional[Dict[str, Any]]:
    for a in release.get("assets") or []:
        if a.get("name") == name: return a
    return None

def sha256_from_asset(asset: Dict[str, Any]) -> Optional[str]:
    if not asset: return None
    m = re.match(r"^sha256:([0-9a-f]{64})$", (asset.get("digest") or "").strip().lower())
    return m.group(1) if m else None

def pick_latest(releases: List[Dict[str, Any]], nightly: bool = False) -> Optional[Dict[str, Any]]:
    for r in releases:
        if r.get("draft"): continue
        tag = r.get("tag_name", "")
        is_nightly = tag.startswith("nightly-")
        if nightly and is_nightly: return r
        if (not nightly) and (not is_nightly): return r
    return None

def fmt_size(n: Any) -> str:
    if not n: return ""
    n = float(n)
    for u in ("o", "Ko", "Mo", "Go"):
        if n < 1024 or u == "Go": return f"{n:.0f} {u}" if u == "o" else f"{n:.1f} {u}"
        n /= 1024
    return ""

def build_card(key: str, release: Dict[str, Any]) -> str:
    name, os_key, primary, title, sub, emoji = ASSET_MAP[key]
    asset = find_asset(release, name)
    if not asset: return ""
    url = html.escape(asset.get("browser_download_url", "#"))
    size = fmt_size(asset.get("size"))
    sha = sha256_from_asset(asset)
    
    sha_html = ""
    if sha:
        vt = f"https://www.virustotal.com/gui/file/{sha}"
        sha_html = (
            '<div class="sha-block">'
            '<div class="sha-row"><span class="sha-label">SHA-256</span>'
            f'<code title="{sha}">{sha[:16]}…{sha[-16:]}</code></div>'
            '<div class="sha-actions">'
            f'<button class="btn-copy" data-copy="{sha}" aria-label="Copier le hash">Copier</button>'
            f'<a class="btn-vt" href="{vt}" target="_blank" rel="noopener">VirusTotal</a>'
            '</div></div>'
        )
    
    flag = ' data-primary="1"' if primary else ''
    rec_pill = '<span class="rec-pill">Recommandé</span>' if primary else ''
    
    return (
        f'<article class="dl-card" data-os="{os_key}"{flag}>'
        f'{rec_pill}'
        '<div class="dl-head">'
        f'<span class="dl-emoji" aria-hidden="true">{emoji}</span>'
        '<div>'
        f'<h3 class="dl-title">{html.escape(title)}</h3>'
        f'<p class="dl-sub">{html.escape(sub)} · {size}</p>'
        '</div></div>'
        f'<a class="btn-dl" href="{url}" download aria-label="Télécharger {html.escape(title)}">Télécharger</a>'
        f'{sha_html}</article>'
    )

def build_update_json(release: Optional[Dict[str, Any]]) -> Dict[str, Any]:
    asset = find_asset(release, "BirdNET-Go-Windows.exe") if release else None
    return {
        "tag": release.get("tag_name") if release else None,
        "prerelease": bool(release.get("prerelease")) if release else False,
        "url": asset.get("browser_download_url") if asset else None,
        "sha256": sha256_from_asset(asset),
    }

HTML_TEMPLATE = """<!doctype html>
<html lang="fr">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="dark">
<meta name="description" content="Panneau de contrôle local et sécurisé pour BirdNET-Go. Projet communautaire non officiel.">
<title>BirdNET-Go Control — Installateur communautaire</title>
<link rel="icon" href="assets/logo.png" type="image/png">
<style>
:root {
  --bg: #000000;
  --fg: #ededed;
  --muted: #888888;
  --border: #333333;
  --border-hover: #555555;
  --accent: #0070f3;
  --danger: #e00;
  --font-sans: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
  --font-mono: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
}
* { box-sizing: border-box; margin: 0; padding: 0; }
body {
  font-family: var(--font-sans);
  background-color: var(--bg);
  color: var(--fg);
  line-height: 1.5;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}
a { color: var(--fg); text-decoration: none; transition: color 0.15s ease; }
a:hover { color: var(--muted); }
.wrap { max-width: 960px; margin: 0 auto; padding: 0 24px; }

/* --- Header --- */
header { padding: 80px 0 60px; text-align: center; border-bottom: 1px solid var(--border); }
.logo-row { display: flex; align-items: center; justify-content: center; gap: 16px; margin-bottom: 24px; }
.logo-row img { width: 48px; height: 48px; border-radius: 8px; }
h1 { font-size: 32px; font-weight: 600; letter-spacing: -0.04em; color: #ffffff; }
.tagline { color: var(--muted); font-size: 18px; max-width: 580px; margin: 0 auto 32px; letter-spacing: -0.01em; }
.badges { display: flex; flex-wrap: wrap; justify-content: center; gap: 12px; }
.disclaimer-pill, .ver-pill {
  display: inline-flex; align-items: center; gap: 8px; padding: 6px 12px; border-radius: 6px;
  font-size: 13px; border: 1px solid var(--border); background: #0a0a0a;
}
.disclaimer-pill { color: var(--muted); }
.disclaimer-pill strong { color: var(--danger); }
.disclaimer-pill a { text-decoration: underline; text-underline-offset: 2px; }
.ver-pill { font-family: var(--font-mono); font-size: 12px; }

/* --- Sections --- */
section { margin: 64px 0; }
h2 { font-size: 20px; font-weight: 600; letter-spacing: -0.02em; margin-bottom: 24px; padding-bottom: 12px; border-bottom: 1px solid var(--border); }
.lead { color: var(--muted); font-size: 14px; margin: -12px 0 24px; }

/* --- Steps --- */
.steps { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 16px; }
.step { border: 1px solid var(--border); border-radius: 8px; padding: 24px; background: #000; transition: border-color 0.2s ease; }
.step:hover { border-color: var(--border-hover); }
.step-header { display: flex; align-items: center; gap: 12px; margin-bottom: 12px; }
.step-n { display: flex; align-items: center; justify-content: center; width: 24px; height: 24px; background: var(--fg); color: var(--bg); font-size: 13px; font-weight: 600; border-radius: 50%; }
.step h3 { font-size: 16px; font-weight: 500; color: #fff; }
.step p { color: var(--muted); font-size: 14px; }

/* --- Screenshots --- */
.shots { display: grid; grid-template-columns: 1.6fr 1fr; gap: 16px; }
.shot { background: #0a0a0a; border: 1px solid var(--border); border-radius: 8px; overflow: hidden; }
.shot img { width: 100%; height: auto; display: block; }
.shot-col { display: flex; flex-direction: column; gap: 16px; }
@media(max-width: 640px) { .shots { grid-template-columns: 1fr; } }

/* --- Download Cards --- */
.dl-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 16px; }
.dl-card { border: 1px solid var(--border); border-radius: 8px; padding: 24px; display: flex; flex-direction: column; background: #000; position: relative; transition: all 0.2s ease; }
.dl-card:hover { border-color: var(--border-hover); }
.dl-card.is-recommended { border-color: var(--fg); }
.rec-pill { position: absolute; top: 24px; right: 24px; background: #111; color: var(--fg); border: 1px solid var(--border); font-size: 11px; font-weight: 500; padding: 4px 8px; border-radius: 4px; display: none; }
.dl-card.is-recommended .rec-pill { display: block; }
.dl-head { display: flex; align-items: center; gap: 12px; margin-bottom: 24px; }
.dl-emoji { font-size: 24px; }
.dl-title { font-size: 16px; font-weight: 500; color: #fff; }
.dl-sub { font-family: var(--font-mono); font-size: 12px; color: var(--muted); margin-top: 4px; }
.btn-dl { display: flex; align-items: center; justify-content: center; gap: 8px; background: var(--fg); color: var(--bg); font-weight: 500; font-size: 14px; padding: 12px; border-radius: 6px; transition: opacity 0.2s ease; margin-top: auto; border: none; cursor: pointer; }
.btn-dl:hover { opacity: 0.8; color: var(--bg); }

/* SHA Section */
.sha-block { margin-top: 24px; padding-top: 16px; border-top: 1px solid var(--border); }
.sha-row { display: flex; align-items: center; gap: 8px; margin-bottom: 12px; }
.sha-label { font-size: 11px; font-weight: 500; color: var(--muted); text-transform: uppercase; letter-spacing: 0.05em; }
.sha-row code { color: var(--muted); font-family: var(--font-mono); font-size: 12px; word-break: break-all; }
.sha-actions { display: flex; gap: 8px; }
.btn-copy, .btn-vt { flex: 1; text-align: center; padding: 8px; border-radius: 6px; font-size: 12px; font-weight: 500; cursor: pointer; border: 1px solid var(--border); background: transparent; color: var(--fg); transition: all 0.2s ease; font-family: var(--font-sans); }
.btn-copy:hover, .btn-vt:hover { background: #111; border-color: var(--border-hover); }

/* --- Official Box --- */
.official-box { border: 1px solid var(--border); border-left: 3px solid var(--danger); border-radius: 8px; padding: 24px; background: #0a0a0a; }
.official-box h2 { border-bottom: none; margin-bottom: 12px; padding-bottom: 0; color: #fff; }
.official-box p { color: var(--muted); font-size: 14px; margin-bottom: 12px; }
.official-box strong { color: var(--fg); }
.official-box code { font-family: var(--font-mono); background: #111; padding: 2px 6px; border-radius: 4px; font-size: 13px; }
.official-box .go-official { display: inline-flex; align-items: center; gap: 8px; margin-top: 8px; color: var(--fg); font-weight: 500; font-size: 14px; text-decoration: underline; text-underline-offset: 4px; }

/* --- Trust --- */
.trust { list-style: none; display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 24px; }
.trust li { font-size: 14px; color: var(--muted); }
.trust b { display: block; color: var(--fg); font-weight: 500; margin-bottom: 4px; }
.trust b::before { content: '✓'; color: var(--fg); margin-right: 8px; }

/* --- Footer --- */
footer { text-align: center; color: var(--muted); font-size: 13px; padding: 48px 0; border-top: 1px solid var(--border); margin-top: 64px; }
footer .not-official { font-weight: 500; color: var(--fg); margin-bottom: 8px; }
</style>
</head>
<body>
<div class="wrap">

<header>
  <div class="logo-row">
    <img src="assets/logo.png" alt="Logo BirdNET-Go Control">
    <h1>BirdNET-Go Control</h1>
  </div>
  <p class="tagline">Un panneau de contrôle local, léger et sécurisé pour votre détecteur d'oiseaux.</p>
  
  <div class="badges">
    <div class="disclaimer-pill">
      ⚠️ Projet communautaire <strong>NON OFFICIEL</strong> — sans lien avec <a href="https://github.com/__UPSTREAM__" target="_blank" rel="noopener">tphakala/birdnet-go</a>
    </div>
    <div class="ver-pill">
      Version : __STABLE_TAG__
    </div>
  </div>
</header>

<main>
<section>
  <h2>Comment ça marche</h2>
  <div class="steps">
    <div class="step">
      <div class="step-header">
        <span class="step-n">1</span>
        <h3>Installez le contrôle</h3>
      </div>
      <p>Téléchargez l'installateur ci-dessous. Il configure le moteur officiel et l'interface de gestion en un clic.</p>
    </div>
    <div class="step">
      <div class="step-header">
        <span class="step-n">2</span>
        <h3>Branchez votre micro</h3>
      </div>
      <p>Connectez un microphone USB à votre PC ou Raspberry Pi. L'application le détecte automatiquement.</p>
    </div>
    <div class="step">
      <div class="step-header">
        <span class="step-n">3</span>
        <h3>Écoutez la nature</h3>
      </div>
      <p>Lancez le serveur : l'IA analyse les sons en temps réel et vous alerte sur les espèces détectées.</p>
    </div>
  </div>
</section>

<section>
  <h2>Aperçu de l'application</h2>
  <div class="shots">
    <div class="shot"><img src="screenshots/control.webp" alt="Tableau de bord de contrôle" loading="lazy" decoding="async"></div>
    <div class="shot-col">
      <div class="shot"><img src="screenshots/results.webp" alt="Résultats en direct" loading="lazy" decoding="async"></div>
      <div class="shot"><img src="screenshots/stats.webp" alt="Statistiques" loading="lazy" decoding="async"></div>
    </div>
  </div>
</section>

<section>
  <h2>Téléchargements</h2>
  <p class="lead">Votre système est détecté automatiquement. Vérifiez l'empreinte SHA-256 après téléchargement.</p>
  <div class="dl-grid">__CARDS__</div>
</section>

<section class="official-box">
  <h2>Ce projet n'est pas officiel</h2>
  <p><strong>BirdNET-Go Control</strong> est un panneau de contrôle créé par la communauté. Il n'est ni affilié, ni approuvé, ni maintenu par Tomi P. Hakala, l'auteur du moteur BirdNET-Go.</p>
  <p>Les binaires du moteur sont téléchargés directement et sans modification depuis les releases officielles de <code>__UPSTREAM__</code>. Nous ne distribuons que l'interface de gestion.</p>
  <p>En cas de question sur le moteur lui-même :</p>
  <a class="go-official" href="https://github.com/__UPSTREAM__" target="_blank" rel="noopener">
    Projet officiel BirdNET-Go &rarr;
  </a>
</section>

<section>
  <h2>Transparence</h2>
  <ul class="trust">
    <li><b>Open Source</b> Code auditable dans le dépôt GitHub.</li>
    <li><b>Binaire officiel</b> Moteur non recompilé par nos soins.</li>
    <li><b>SHA-256</b> Empreinte fournie pour vérification.</li>
    <li><b>Vie privée</b> Traitement local, pas de cloud.</li>
  </ul>
</section>
</main>

<footer>
  <p class="not-official">Projet communautaire indépendant. Non affilié au projet officiel.</p>
  <p>__NOW__ &middot; <a href="https://github.com/__REPO__">Dépôt GitHub</a> &middot; Licence MIT</p>
</footer>

</div>

<script>
(function(){
  var ua = navigator.userAgent.toLowerCase();
  var os = 'windows';
  if(ua.indexOf('mac') !== -1) os = 'macos';
  else if(ua.indexOf('linux') !== -1 || ua.indexOf('android') !== -1) os = 'linux';

  var cards = document.querySelectorAll('.dl-card');
  var chosen = null;

  cards.forEach(function(c){
    if(c.dataset.os === os && c.dataset.primary === '1'){ chosen = c; }
  });
  
  if(!chosen){
    cards.forEach(function(c){ if(!chosen && c.dataset.os === 'windows' && c.dataset.primary === '1') chosen = c; });
  }
  
  if(chosen) chosen.classList.add('is-recommended');

  document.querySelectorAll('.btn-copy').forEach(function(b){
    b.addEventListener('click', function(){
      navigator.clipboard.writeText(b.dataset.copy).then(function(){
        var originalText = b.innerText;
        b.innerText = 'Copié !';
        b.style.backgroundColor = '#ededed';
        b.style.color = '#000000';
        
        setTimeout(function(){
          b.innerText = originalText;
          b.style.backgroundColor = '';
          b.style.color = '';
        }, 2000);
      });
    });
  });
})();
</script>
</body>
</html>"""

def main():
    try:
        releases = load_json(RELEASES_FILE) or []
        stable = pick_latest(releases, nightly=False)
        stable_tag = (stable or {}).get("tag_name") or "Inconnue"
        cards = "".join(build_card(k, stable) for k in ASSET_MAP)
        if not cards:
            cards = "<p style='color:var(--muted);grid-column:1/-1;text-align:center;padding:30px'>Aucune release stable disponible.</p>"
        now = datetime.now(timezone.utc).strftime("%d %b %Y")

        page = HTML_TEMPLATE
        page = page.replace("__UPSTREAM__", UPSTREAM)
        page = page.replace("__REPO__", REPO)
        page = page.replace("__STABLE_TAG__", html.escape(stable_tag))
        page = page.replace("__CARDS__", cards)
        page = page.replace("__NOW__", now)

        with open(OUT_HTML, "w", encoding="utf-8") as f:
            f.write(page)
        print(f"✅ {OUT_HTML} généré ({len(page)} octets)")

        with open(OUT_JSON, "w", encoding="utf-8") as f:
            json.dump(build_update_json(stable), f, indent=2)
        print(f"✅ {OUT_JSON} généré")
    except Exception as e:
        print(f"❌ Erreur fatale : {e}", file=sys.stderr)
        sys.exit(1)

if __name__ == "__main__":
    main()
