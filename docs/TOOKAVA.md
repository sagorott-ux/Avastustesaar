# Töökava – Kuressaare linn (Unity)

Uuendatud 20.12.2026. Ainult tehniline; privaatsus vt CLAUDE.md.

## Seis
| Teema | Seis |
|---|---|
| Väekoja uksed/plaadid platsil | parandatud (O-349: fassaadi esikülg ainult platsi poole), pildiga kontrollitud |
| Aknad räästa all, seina piires | parandatud koodis (`FotoAknad`: seina ulatus + räästas), pildiga kinnitamata |
| Värvitoonid (soojad, küllastunud) | `Varvikas` küllastus ×1,5 (×1,25 oli märkamatu, ×1,65 liiga punane), pildiga kinnitamata |
| Ülekäigurajad (sebra) | VALES: triibud asfaldi asemel sillutisel; `TeeJalg` nihutab teele, aga pilt ei muutunud – uuri |
| Aiad | VALES asendis – uurimata |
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
