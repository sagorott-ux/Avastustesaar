# Avastustesaar (Unity) – juhend Claude'ile

Eestikeelne õpi- ja avastusmäng lapsele, Unity 6000.3.28f1 (URP), Kuressaare kesklinn + tegelased. Vasta eesti keeles, lühidalt.

## ⚠️ AVALIK HOIDLA – privaatsus
- Siia **ei kirjutata kunagi**: aadresse (ka lapse kodu), lapse ega pere andmeid, tervise- või käitumismärkmeid, e-posti aadresse, paroole, võtmeid, tokeneid. Mängus ja koodis ei näidata kodu täpset aadressi.
- Hääled (Otti PRO-kloon), 3D-mudelid (Tripo), Oppe sisu ja suured failid on **privaatses hoidlas** `sagorott-ux/Avastustesaar-varad` (kaust `Assets/Resources/{Glb,Voice,Oppe,Kodu2,Lohe}`). Ära lisa neid siia.
- Ehitus tõmbab need saladusega `VARAD_TOKEN`; pildid (`pilv/<nr>/`) ja APK (väljalase `unity-proov`) lähevad samuti privaatsesse hoidlasse. Loe pilte sealt, mitte siit.
- Commitid noreply-aadressiga. Litsentsi ei lisata.

## Ehitus (GitHub Actions, töövoog „Unity proov“, `.github/workflows/unity.yml`)
- Käivitus: muuda `unity/Klotsisaar/.ehitus` ja push. Rida 1: sõnad `android` (APK) ja/või `linux pildid` (Linuxi mängija + pildirobot). Rida 2: lisaargumendid pildirobotile (`-kluba suvi`, `-kmaja x,z,az`, `-kvaated unity/vaated_uks.json`).
- Saladused: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, `ANDROID_DEBUG_KEYSTORE`, `VARAD_TOKEN`. Ära küsi neid vestluses; kasutaja sisestab ise.
- Pildid ~25 min, APK ~35–105 min. Linuxi töö läbimine = kood kompileerub (pilves pole C# kompilaatorit).
- APK ainult kasutaja öeldes. Üks ehitus korraga.

## Kood
- `unity/Klotsisaar/Assets/Scripts/World/Kures*.cs` (partial class `Kures`, võrguehitaja `MB`), `Capture.cs` (pildirobot), `KuresFassaad.cs` (fassaadid, Väekoda).
- Töökava ja avatud vead: `docs/TOOKAVA.md`.
