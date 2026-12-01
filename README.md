<div align="center">
  <img src="assets/logo.png" alt="BirdNET-Go Control Logo" width="120" />
  <h1>🐦 BirdNET-Go Control — Guide d'installation et Panneau de contrôle</h1>
  <p><strong>Installez et gérez BirdNET-Go en 1 clic sur Windows, Linux, Raspberry Pi et macOS.</strong><br />
  Panneau de contrôle WPF multilingue (Windows), interface web locale (Linux / RPi / macOS), installateurs vérifiés SHA-256, mises à jour automatiques.</p>
  <p>
    <a href="https://github.com/timeobonnin-prog/Installation-automatique-de-Birdnet-go/actions/workflows/build-and-release.yml"><img src="https://img.shields.io/github/actions/workflow/status/timeobonnin-prog/Installation-automatique-de-Birdnet-go/build-and-release.yml?label=Build&amp;style=flat-square" alt="Build Status" /></a>
    <img src="https://img.shields.io/badge/License-MIT-green?style=flat-square" alt="License" />
    <img src="https://img.shields.io/badge/Langues-16-blue?style=flat-square" alt="16 langues" />
  </p>
  <p><em>⚠️ <strong>Projet communautaire non officiel.</strong> Le moteur BirdNET-Go provient directement de <a href="https://github.com/tphakala/birdnet-go">tphakala/birdnet-go</a>.</em></p>
</div>

<hr />

<h2>🧭 Quelle interface pour quelle plateforme ?</h2>
<table>
  <thead>
    <tr>
      <th>Plateforme</th>
      <th>Service BirdNET-Go</th>
      <th>Panneau WPF</th>
      <th>Interface web locale</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td>🪟 <strong>Windows</strong></td>
      <td align="center">✅</td>
      <td align="center">✅ <em>(interface graphique native)</em></td>
      <td align="center">✅</td>
    </tr>
    <tr>
      <td>🐧 <strong>Linux x64</strong></td>
      <td align="center">✅</td>
      <td align="center">❌</td>
      <td align="center">✅ <code>http://localhost:8080</code></td>
    </tr>
    <tr>
      <td>🍓 <strong>Raspberry Pi</strong></td>
      <td align="center">✅</td>
      <td align="center">❌</td>
      <td align="center">✅ <code>http://localhost:8080</code></td>
    </tr>
    <tr>
      <td>🍎 <strong>macOS (ARM)</strong></td>
      <td align="center">✅</td>
      <td align="center">❌</td>
      <td align="center">✅ <code>http://localhost:8080</code></td>
    </tr>
  </tbody>
</table>
<blockquote>
  <strong>À retenir</strong> : le <strong>panneau de contrôle graphique WPF est réservé à Windows</strong> (technologie .NET WPF). Sous <strong>Linux, Raspberry Pi et macOS</strong>, l'application installe le <strong>service BirdNET-Go</strong> qui démarre automatiquement et expose son <strong>interface web locale</strong> sur le port <code>8080</code> (modifiable dans <code>config.yaml</code>, clé <code>birdnet.webserver.port</code>).<br />
  Le service est identique sur toutes les plateformes ; seule l'enveloppe graphique change.
</blockquote>

<h2>🚀 Installation rapide</h2>
<p>Téléchargez la dernière version depuis les <a href="https://github.com/timeobonnin-prog/Installation-automatique-de-Birdnet-go/releases">Releases</a> :</p>
<table>
  <thead>
    <tr>
      <th>Plateforme</th>
      <th>Fichier</th>
      <th>Commande d'installation</th>
      <th>Interface disponible</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td>🪟 <strong>Windows</strong></td>
      <td><code>BirdNET-Go-Windows.exe</code></td>
      <td>Double-clic, ou utilisez le <code>.zip</code> portable sans installation</td>
      <td>Panneau WPF + interface web</td>
    </tr>
    <tr>
      <td>🐧 <strong>Linux x64</strong></td>
      <td><code>BirdNET-Go-Linux-x64.deb</code></td>
      <td><code>sudo apt install ./BirdNET-Go-Linux-x64.deb</code></td>
      <td>Interface web locale</td>
    </tr>
    <tr>
      <td>🍓 <strong>Raspberry Pi</strong></td>
      <td><code>BirdNET-Go-RaspberryPi.deb</code></td>
      <td><code>sudo apt install ./BirdNET-Go-RaspberryPi.deb</code></td>
      <td>Interface web locale</td>
    </tr>
    <tr>
      <td>🍎 <strong>macOS (ARM)</strong></td>
      <td><code>BirdNET-Go-macOS.pkg</code></td>
      <td>Double-clic sur le paquet</td>
      <td>Interface web locale</td>
    </tr>
  </tbody>
</table>
<blockquote>💡 <strong>Astuce :</strong> les releases sont générées automatiquement chaque jour à 15h55 UTC ou à chaque nouveau tag.</blockquote>

<h2>✨ Fonctionnalités principales</h2>
<ul>
  <li>🎛️ <strong>Contrôle serveur</strong> <em>(Windows)</em> : démarrage/arrêt du moteur en 1 clic, watchdog anti-crash (3 redémarrages auto), synchronisation du port avec le <code>config.yaml</code> du moteur.</li>
  <li>🎤 <strong>Assistant microphone</strong> <em>(Windows)</em> : liste déroulante des périphériques audio détectés, mémorisation du choix, VU-mètre en direct pour vérifier que le micro capte bien le son.</li>
  <li>📍 <strong>Réglage rapide de la localisation</strong> <em>(Windows)</em> : saisie d'une ville ou de coordonnées GPS, géocodage automatique et écriture dans <code>config.yaml</code> (<code>birdnet.latitude</code> / <code>birdnet.longitude</code>).</li>
  <li>📊 <strong>Résultats en direct</strong> : pastille de statut, latence en ms, compteur de détections du jour et dernière espèce identifiée.</li>
  <li>📈 <strong>Statistiques avancées</strong> : graphique sparkline sur 24h, top 5 des espèces, export des données en CSV.</li>
  <li>🔄 <strong>Mises à jour in-app</strong> : mise à jour du contrôleur et du moteur en 1 clic, avec vérification cryptographique SHA-256 avant installation.</li>
  <li>🌍 <strong>16 langues</strong> : FR, EN, DE, ES, IT, PT, NL, PL, CS, SK, HU, DA, SV, NB, FI, LV (avec aperçu instantané des traductions).</li>
  <li>💾 <strong>Backup / Restore</strong> : sauvegarde et restauration zip horodatée de tous les réglages et de la configuration du moteur.</li>
  <li>📜 <strong>Visionneuse de logs</strong> : interface intégrée pour consulter les journaux d'activité en temps réel.</li>
  <li>⌨️ <strong>Raccourci global</strong> <em>(Windows)</em> : <code>Ctrl+Alt+B</code> pour afficher/masquer l'application depuis n'importe où.</li>
  <li>🔒 <strong>Single-instance</strong> : protection par mutex et NamedPipe pour éviter les doublons d'exécution.</li>
  <li>📦 <strong>Self-contained</strong> : aucun runtime .NET externe requis chez l'utilisateur final.</li>
</ul>

<h2>🔐 Sécurité et transparence</h2>
<ol>
  <li><strong>Source officielle</strong> : les binaires du moteur BirdNET-Go sont téléchargés directement depuis les releases de <code>tphakala/birdnet-go</code>, jamais recompilés ni modifiés.</li>
  <li><strong>SHA-256 vérifié</strong> : chaque installateur est hashé et comparé au digest officiel de GitHub avant exécution. Toute différence annule l'installation.</li>
  <li><strong>Attestation de provenance</strong> : chaque binaire Windows est accompagné d'une attestation signée générée par GitHub Actions (<code>actions/attest-build-provenance</code>), vérifiable publiquement via <code>gh attestation verify</code>.</li>
  <li><strong>100 % open source</strong> : l'intégralité du code source du panneau de contrôle est disponible dans le dossier <code>src/</code> et est entièrement auditable.</li>
  <li><strong>Canal de mise à jour statique</strong> : l'application lit un simple fichier <code>update.json</code> hébergé sur GitHub Pages (aucun quota d'API GitHub, aucune limite de débit).</li>
</ol>

<h2>🖥️ Captures d'écran</h2>
<table>
  <thead>
    <tr>
      <th>Contrôle</th>
      <th>Résultats</th>
      <th>Statistiques</th>
    </tr>
  </thead>
  <tbody>
    <tr>
      <td><a href="screenshots/control.webp"><img src="screenshots/control.webp" alt="Tableau de bord de contrôle" width="320" /></a></td>
      <td><a href="screenshots/results.webp"><img src="screenshots/results.webp" alt="Résultats en direct" width="320" /></a></td>
      <td><a href="screenshots/stats.webp"><img src="screenshots/stats.webp" alt="Statistiques" width="320" /></a></td>
    </tr>
  </tbody>
</table>

<h2>⚙️ Paramètres d'installation avancés (Windows)</h2>
<p>L'installateur Inno Setup prend en charge plusieurs paramètres en ligne de commande pour les déploiements automatisés :</p>
<ul>
  <li><strong>Port personnalisé</strong> (défaut 8080) :
    <pre><code>BirdNET-Go-Windows.exe /VERYSILENT /PORT=9090</code></pre>
  </li>
  <li><strong>Mode réparation</strong> (réinstalle sans toucher aux réglages existants) :
    <pre><code>BirdNET-Go-Windows.exe /REPAIR</code></pre>
  </li>
  <li><strong>Installation silencieuse complète</strong> :
    <pre><code>BirdNET-Go-Windows.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /PORT=8080</code></pre>
  </li>
</ul>

<h2>🛡️ Note sur les alertes antivirus</h2>
<p>Si votre antivirus (BitDefender, Windows Defender, etc.) signale <code>BirdNET-Go-Control.exe</code> après installation, il s'agit d'un <strong>faux positif heuristique</strong>. Depuis la version 1.1.0 :</p>
<ul>
  <li>Le binaire est publié <strong>sans compression Single-File</strong> (<code>EnableCompressionInSingleFile=false</code>), ce qui réduit très fortement les alertes.</li>
  <li>Une <strong>attestation de provenance GitHub</strong> est générée automatiquement à chaque release.</li>
  <li>Une <strong>signature de code gratuite</strong> est en cours d'obtention via <a href="https://signpath.io/">SignPath.io</a> (offre open source).</li>
</ul>
<p>En attendant, vous pouvez :</p>
<ol>
  <li>Vérifier que le fichier provient bien des <a href="https://github.com/timeobonnin-prog/Installation-automatique-de-Birdnet-go/releases">releases officielles</a> de ce dépôt.</li>
  <li>Comparer le hash SHA-256 affiché dans les release notes avec celui de votre fichier (<code>Get-FileHash BirdNET-Go-Control.exe -Algorithm SHA256</code> sous PowerShell).</li>
  <li>Soumettre le binaire à votre éditeur antivirus (<a href="https://www.microsoft.com/en-us/wdsi/filesubmission">Microsoft</a>, <a href="https://www.bitdefender.com/submit/">BitDefender</a>) — le faux positif est généralement levé sous 48&nbsp;h.</li>
</ol>

<h2>🏗️ Développement</h2>
<p>Pour lancer l'application en mode développement :</p>
<pre><code>dotnet run --project src/BirdNET-Go-Control.csproj</code></pre>
<p><strong>Prérequis :</strong> .NET 8 SDK, environnement Windows (pour WPF).</p>

<h2>🤝 Contribuer</h2>
<p>Les Pull Requests sont les bienvenues ! Avant d'ouvrir une PR, veuillez vous assurer que :</p>
<ol>
  <li>La commande <code>dotnet build src/BirdNET-Go-Control.csproj</code> passe sans erreur.</li>
  <li>Les nouvelles clés de traduction sont ajoutées dans <code>src/Loc.cs</code> pour les 16 langues si vous ajoutez du texte visible.</li>
  <li>Les messages de commit suivent la norme <a href="https://www.conventionalcommits.org/">Conventional Commits</a>.</li>
</ol>

<h2>📄 Licence</h2>
<p>Ce projet est sous licence <strong>MIT</strong>. Voir le fichier <a href="docs/LICENSE"><code>LICENSE</code></a> pour plus de détails.</p>
<blockquote><strong>Non affilié</strong> au projet officiel BirdNET-Go de Tomi P. Hakala (<a href="https://github.com/tphakala/birdnet-go">tphakala/birdnet-go</a>), que nous remercions chaleureusement pour leur excellent travail.</blockquote>
