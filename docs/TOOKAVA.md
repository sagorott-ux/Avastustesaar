# Töökava – Kuressaare linn (Unity)

Uuendatud 20.12.2026. Ainult tehniline; privaatsus vt CLAUDE.md.

## Seis
| Teema | Seis |
|---|---|
| Väekoja uksed/plaadid platsil | parandatud (O-349: fassaadi esikülg ainult platsi poole), pildiga kontrollitud |
| Aknad räästa all, seina piires | parandatud koodis (`FotoAknad`: seina ulatus + räästas), pildiga kinnitamata |
| Värvitoonid (soojad, küllastunud) | `Varvikas` küllastus ×1,5 (×1,25 oli märkamatu, ×1,65 liiga punane), pildiga kinnitamata |
| Ülekäigurajad (sebra) | 22.12 koodis (O-350, KONTROLLIMATA): triibud peavad tervelt asfaldile (`AsfaltTeel`), kate vahetuse kohas nihutatakse piki teed ≤4,5 m, muidu jäetakse ära. Põhjus: OSM-i ülekäik on Lasteaia/Kauba ristmikul, kus asfalt läheb sillutiseks; triibud jäid sillutisele. Lüliti `-khide sebra350` |
| Aiad | 22.12 koodis (O-350, KONTROLLIMATA): tavalised aiad (liik <8) lõigatakse hoonete ja asfaltsõidutee kohalt (`AedPuhasta`; andmetes oli 12 aeda osaliselt hoones/teel, nt liik 2 nr 25 pooleldi hoones). Käsitsi eriaiad ei muutu. Lüliti `-khide aed350` |
| Liiklus | 23.12 (Ott: „autosid oluliselt rohkem ja päris liiklus“) `World/KuresLiiklus.cs`, KONTROLLIMATA, kompileerimata: ~26 sõitvat autot (OSM-i sõiduteede graafik, parempoolne liiklus, pikivahe, aeglustus käänakutes, peatus mängija ees, spawn 70–190 m, taaskasutus >230 m, jalakäijate plats välja). **Ristmiku eesõigus**: kõrgem teeklass (primary>secondary>tertiary>residential) enne, võrdsel parempoolne, vasakule pööraja annab vastutulijale teed, seisma jäänud (4 s) sõidab läbi. **Liigid laiendatavad**: `Kures.LiiklusLiigid` (id, kaal, mall 0..4 või mudel-tehas, pikkus, kiirus, värvid) ja `Kures.LiiklusLisa(...)`; uus mark/mudel = üks rida/kutse (mudel: ees = +X, jalamil y = 0). Valmismudeli import ja kerevärv: `LgLiik.yaw/sobita` (pööra ees = +X, skaleeri pikkusele, jalam y = 0) ja `Kures.LgVarvi` (materjal „kere“/„body“/„paint“ saab värvi; kui seda pole ja `toonKogu` = ühe materjaliga valge kerega Tripo mudel, korrutatakse kõik materjalid värviga). Ott 23.12: autopark = Eesti levinuimad autod, värve vahetades täis; parkivate autode jaoks valmismudelitega on vaja eraldi instantsimine (praegu parkivad = KuresAuto mallid, värv tipuvärvina). Parkivaid autosid ei lisa. Lüliti `-khide liiklus` |
| Pingid väljakul | Ott 22.12: keskväljaku pingid = erinevatest moodulitest murdunud pikk rida. Mudelid tulevad Tripo lõimest (pink_madal, pink_seljatugi, pink_blokk, pink_taimekast, pink_nurk); paigutust teha alles pärast mudeleid |
| Ehitus uues hoidlas | BLOKK: puudub UNITY_LICENSE (Unity_lic.ulf) ja ANDROID_DEBUG_KEYSTORE; ootab MSI-d / teist arvutit / 1.01 vana hoidlat. Kompileerimata ja pildiga kontrollimata |
| Mapillary | API töötab sessioonist (`graph.mapillary.com`, token ainult sessiooni saladuses) |

## Töövoog
1. Muuda koodi, push haru `claude/kuressaare`.
2. `.ehitus` → `linux pildid` (+ rida 2) → pildid privaatses hoidlas `pilv/<nr>/` → vaata ise üle.
3. Paranda kuni puhas; APK alles kasutaja loal.
4. Üks tagasiside-ring korraga, kasutajale üks vastus + 1–2 pilti.

## Pildirobot
`-kseq kures -kfps 30 -kq 2`, lisaks rida 2: `-kluba suvi`, `-kmaja x,z,az…`, `-kvaated unity/vaated_uks.json` (`[{"n","c":[x,y,z],"l":[x,y,z],"f":fov}]`, tulemus `v_<n>.jpg`). `Env.Hide("nimi")` = lüliti käsurealt `-khide nimi`.

## Edasi
- Sebra ja aiad Mapillary fotode järgi (enne uuri debug-vaadetega, kus joon tegelikult on).
- Uued Tripo tegelased/loomad/soengud (privaatses hoidlas) sidumine mängu.
- Purskkaev, lipud, platsi detailid.

## Tripo automudelid (23.12, kontrollimata – pole ehitust)
- 59 autot (`p10`…`p71`), failid privaatses hoidlas `Avastustesaar-varad` → `Assets/Resources/Glb/Auto_<id>_tripo.bytes` (LOD0 ≤4 700 kolm.) ja `Auto_<id>_l1_tripo.bytes` (LOD1 ~1 250), nimekiri `Auto_lista.txt`. Pikkus failis 1,0, ees +X (Glb-lugeja peegeldab x → mudel pööratakse 180°), sõlmed `kere`, `osad`, `ratas_ees_1/2`, `ratas_taga_1/2` → `_veere` (Z) → `_mesh`.
- Kood `KuresLiiklus.cs`: `GlbAutod` (tabel `AUTO_TABEL` id:pikkus m:osakaal; vanad kastiautod kaal 0, kui ≥10 mudelit), `LgInst` (mall + koopia, kere tekstuur `Glb.KereTekstuur(värv)`: ainult heledad vähese küllastusega pikslid saavad värvi, klaas/tuled jäävad; 512 px, vahemälu värvi kaupa), `LgRattad` (veeremine = tee / raadius, esirataste pööre sõidusuuna muutusest), LOD0 < 50 m (max 10), LOD1 kaugemal.
- Parkivad: `ParkKaader` – tükis, mille parkivate autode võrk on < 34 m, tulevad LOD1 mudelid (max 60 korraga, 2 tk / 0,25 s), vana võrk peidus (`AutoAste` + `ParkGlb`), > 46 m tagasi. Valik asukoha räsiga (`LgPark`). Bussid (`d.L ≥ 12`) jäävad vanaks.
- Lülitid: `-khide autoglb` (kõik vanaks), `-khide autotekst` (kere värv terve kere korrutusega).
- Mõõtmata/ohud: kere tekstuuri värvimise viivitus (~30 ms uue värvi kohta), mälu (Glb vahemälu hoiab iga kasutatud mudeli baidid), kere „heleduse“ künnised, rataste pöörlemise suund, esirataste pööre, pikkused on Tripo hinnangud. Esimene ehitus: vaata `[K] automudeleid` logi, FPS ja pilte.

