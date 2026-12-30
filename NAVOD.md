# Prop Wash

Realistický FPV dron na 3D myš: letecká škola, preteky a voľné lietanie. Hra je v angličtine.

**Spustenie:** `dist\Prop Wash\PropWash.exe`. Nič netreba inštalovať.

## Tri ovládania
| | Čo robí čiapka | Keď ju pustíš |
|---|---|---|
| **Acro** | nakloníš ju a dron sa *otáča*, čím viac, tým rýchlejšie; zdvih pridáva plyn | ostane naklonený tak, ako bol |
| **Angle** (tréning) | posun vpred a vzad nastaví rýchlosť, náklon nakloní dron, otočenie otáča, zdvih mení výšku | vyrovná sa, zabrzdí a drží výšku |
| **Free** (kamera) | kamera sa posúva a otáča presne ako čiapka, vo všetkých šiestich osiach | zastane |

**Angle:** plný posun vpred je 72 km/h, v nastaveniach sa dá zmeniť od 30 do 110. Keď čiapku nakloníš, platí náklon a rýchlosť si riadiš ním. Samočinné brzdenie sa dá vypnúť, potom dron po pustení kĺže ďalej.

**Free** nemá fyziku ani dron, len sa zastaví o prekážky. Keď z nej prepneš na Angle alebo Acro, dron sa objaví vo vzduchu tam, kde bola kamera, takže sa ňou dá dron aj preniesť.

**Plyn v Acro:** stred čiapky znamená visenie, zdvihnutím pridáš a zatlačením uberieš. Klávesom **T** ho prepneš tak, že ostane tam, kde ho necháš, ako na skutočnej vysielačke. V lekciách s Angle je to vypnuté.

## Letecká škola
Lekcie idú od vzletu v Angle po triky v Acro. Nič nie je zamknuté.
- **Watch the teacher** ukáže lekciu: letí učiteľ a dole vidíš, ako pri tom hýbe čiapkou.
- Jedna hviezda je za zvládnutie, ďalšie za čas a presnosť. Náraz alebo tlačidlo 3 stojí jednu hviezdu. Po lekcii sa dozvieš, čo chýba k ďalšej.
- Po náraze pokračuješ tlačidlom 3, tlačidlo 4 začne lekciu odznova.

## Preteky
- Letí sa v Acro alebo Angle, časy sa pamätajú zvlášť. Na štyroch tratiach má Angle o niečo voľnejšie medailové časy, lebo sa v ňom tak rýchlo letieť nedá.
- Súperi sú nahraté lety automatických pilotov v tej istej fyzike. Nedá sa do nich naraziť.
- Bledý dron je tvoj vlastný najlepší let.
- Brány treba preletieť v poradí a spredu. Ktorá je ďalšia, ukazuje svetlý rám, a keď je mimo obrazu, šípka na okraji.
- Tlačidlo 3 ťa vráti za poslednú preletenú bránu, čas beží ďalej.

## Tlačidlá
| 3D myš | Klávesnica | |
|---|---|---|
| 1 | 1, 2, 3 | Acro, Angle, Free |
| 2 | C | kamera: z drona, za dronom, zo zeme; vo Free rýchlosť 4, 12 alebo 35 m/s |
| 3 | medzerník | znova do vzduchu; vo Free vyrovná horizont |
| 4 | R | späť na štart s novou batériou; v lekcii a pretekoch odznova |
| Menu | Esc | ponuka |
| | T | plyn ostáva / stred je visenie |
| | M, F11 | stlmiť zvuk, celá obrazovka |

Bez 3D myši: šípky posúvajú, PageUp a PageDown zdvih, W/S a A/D náklon, Q/E otočenie.

Po náraze, po ponuke a po zmene ovládania dron čaká, kým čiapku pustíš. V ponuke sa pohybuješ posúvaním čiapky, jej zatlačenie nadol je Enter.

## Čo treba vedieť pri lietaní
- Kým stojíš na zemi, vidíš z kamery hlavne oblohu: je naklonená o 25° nahor, aby si pri rýchlom lete videl dopredu. Uhol zmeníš v nastaveniach.
- Keď klesáš priamo dolu, dron padá do vlastného vírenia (**prop wash**), trasie sa a stráca ťah. Pomôže letieť zároveň dopredu.
- Batéria vydrží vo visení asi 10 minút, pri rýchlom lietaní len pár minút.
- Signál slabne od 230 m a za stromami, okolo 400 m sa stratí a motory sa vypnú.

## Obraz
Kvalitu vyberie hra pri prvom spustení podľa grafiky, v nastaveniach ju zmeníš. Pomáha napájanie zo siete a výkonný režim v OMEN Gaming Hub.

## Tlačidlá 1 až 4 a Menu otvárajú okná 3Dconnexion?
Raz spusti v PowerShelli `tools\3dx-buttons-in-game.ps1`. Vypne ich len v tejto hre, `-Undo` to vráti.
