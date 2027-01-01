# Prop Wash

Realistický FPV dron na 3D myš, Xbox ovládač alebo RC vysielačku: letecká škola, preteky, minihry a voľné lietanie nad lúkou aj v meste. Hra je v angličtine.

## Inštalácia
Treba Windows 10 alebo 11 (64-bitový), grafickú kartu s aktuálnymi ovládačmi a asi 300 MB miesta. Nič ďalšie sa neinštaluje.

1. Otvor [poslednú verziu hry](https://github.com/palkinator/prop-wash/releases/latest). Účet na GitHube netreba.
2. V časti **Assets** klikni na `PropWash-…-windows.zip` a počkaj, kým sa stiahne.
3. Klikni naň pravým tlačidlom, zvoľ **Extrahovať všetko** a vyber priečinok, napríklad `Dokumenty\Prop Wash`. Nedávaj ho do `Program Files`, tam by sa hra nemohla sama aktualizovať.
4. V priečinku spusti `PropWash.exe`. Ak sa objaví modré okno **Systém Windows ochránil váš počítač**, klikni na **Ďalšie informácie** a potom na tlačidlo, ktoré hru aj tak spustí. Hra nie je podpísaná, preto sa Windows pýta.
5. Prvé spustenie trvá o niečo dlhšie.

**Inštalácia bez rozbaľovania:** stiahni si len [Update.cmd](https://github.com/palkinator/prop-wash/releases/latest/download/Update.cmd), ulož ho do nového prázdneho priečinka a spusti. Stiahne do neho celú hru.

**Ovládanie:** 3D myš, Xbox ovládač aj RC vysielačku stačí pripojiť cez USB, hra si ich nájde sama. Niektoré vysielačky treba raz nastaviť, pozri [RC vysielačka](#rc-vysielačka). 3D myš funguje aj bez programu 3DxWare. Dá sa lietať aj klávesnicou. Obraz do headsetu opisuje časť [Okuliare Meta Quest 2](#okuliare-meta-quest-2).

**Odkaz na plochu:** pravým tlačidlom na `PropWash.exe`, **Zobraziť ďalšie možnosti**, **Odoslať kam**, **Pracovná plocha**.

### Aktualizácia
Zavri hru a dvakrát klikni na `Update.cmd` v jej priečinku. Porovná tvoju verziu s najnovšou na GitHube, a ak je tam novšia, stiahne ju a vymení. Lety, časy a nastavenia ostanú.
- Ak sa Windows spýta, či súbor z internetu spustiť, potvrď to.
- Ak GitHub aktualizácii neodpovie, otvorí sa stránka v prehliadači. Klikni na nej na `PropWash-…-windows.zip` a okno aktualizácie nechaj otvorené. Stiahnutý súbor si nájde a nainštaluje.

### Odinštalovanie
Zmaž priečinok s hrou. Lety, časy a nastavenia sú inde, v `%APPDATA%\Godot\app_userdata\Prop Wash`. Tento priečinok zmaž len vtedy, ak ich už nechceš. Keď ho na novom počítači nahradíš tým zo starého, prenesieš ich.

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
Na lúke je 19 lekcií, od vzletu v Angle po triky v Acro. V meste je ďalších osem: let ulicou, pristátie na streche, parkovací dom, zákruty okolo rohov, prejazdy do dvorov, let popod mosty, šachta a pád popri veži. Miesto prepneš hore v zozname. Nič nie je zamknuté.
- **Watch the teacher** ukáže lekciu: letí učiteľ a dole vidíš, ako pri tom hýbe čiapkou.
- Jedna hviezda je za zvládnutie, ďalšie za čas a presnosť. Náraz alebo tlačidlo 3 stojí jednu hviezdu. Po lekcii sa dozvieš, čo chýba k ďalšej.
- Po náraze pokračuješ tlačidlom 3, tlačidlo 4 začne lekciu odznova.

## Preteky
- Deväť tratí je na lúke, deväť v meste. Dve z nich vedú starou továrňou: **The old foundry** (dve kolá halami) a ťažká **Down the chimney** (galéria, diera v streche, komín, kanál a schodisko naraz). Letí sa v Acro alebo Angle, časy sa pamätajú zvlášť. Na niektorých tratiach má Angle o niečo voľnejšie medailové časy, lebo sa v ňom tak rýchlo letieť nedá.
- Súperi sú nahraté lety automatických pilotov v tej istej fyzike. Nedá sa do nich naraziť.
- Bledý dron je tvoj vlastný najlepší let.
- Brány treba preletieť v poradí a spredu. Ktorá je ďalšia, ukazuje svetlý rám, a keď je mimo obrazu, šípka na okraji.
- Tlačidlo 3 ťa vráti za poslednú preletenú bránu, čas beží ďalej.

## Minihry (Games)
Výsledok sa pamätá zvlášť pre Acro a Angle. Letí sa sám a bez vetra, na začiatku je odpočet.

| Hra | Čo treba robiť |
|---|---|
| **Balloon hunt** | za 90 s prasknúť čo najviac balónov nad mestom; malé zlaté sú v úzkych miestach a dávajú trojnásobok |
| **Balloons on the meadow** | to isté na lúke za 60 s |
| **Gap hunt** | preletieť dvanásť otvorov v ľubovoľnom poradí čo najrýchlejšie; dotyk stojí 2 s |
| **Back yards** | štrnásť otvorov nízko pri zemi na západe mesta: kontajnery, ihrisko, zrúcanina, garáže, sklená strecha |
| **High and low** | štrnásť otvorov na východe, od mosta vo výške 48 m po pätu výťahovej šachty |
| **Trick run** | 90 s trikov za body, len v Acro; rýchlo za sebou sa násobia, pád vezme body, ktoré ešte nie sú isté |
| **Chase cam** | filmovať idúce auto: držať ho v obraze zo 4 až 15 m |
| **Air mail** | rozviezť päť balíkov: nad plochou chvíľu visieť, doniesť ku kruhom a pustiť **tlačidlom 3** |
| **Inspection** | odfotiť osem miest: zastaviť 2 až 6 m pred nimi, mať ich v strede obrazu a vydržať |
| **Moving deck** | trikrát pristáť na idúcom nákladiaku, zakaždým rýchlejšom |
| **Short circuit** | v továrni preletieť cez iskry skôr, ako sa okolo nich zavrie kruh; času je stále menej, tretia prepálená poistka hru skončí |
| **Follow the leader** | držať sa za dronom, ktorý letí továrňou: body sú za každý meter, najviac pod 5 m; počká, keď zaostaneš |
| **Foundry gaps** | preletieť štrnásť otvorov v továrni v ľubovoľnom poradí a z ktorejkoľvek strany; dotyk stojí 2 s |

## Mesto
Miesto na voľné lietanie vyberieš v **Free flight**. Prvé otvorenie mesta trvá niekoľko sekúnd, potom je už pripravené. Pri voľnom lietaní jazdia autá a raz za minútu prejde vlak. Do áut sa dá naraziť, na strechách a na nákladiaku sa dá pristáť. Voda v kanáli dron zničí.

**Odkiaľ štartuješ:** v **Free flight** vyber **City** a pod tým miesto štartu. Je ich desať: námestie, stará továreň, kontajnerový dvor, severné, západné a južné sídlisko, výťahová veža, sklady, kaplnka a zrúcanina. Zmeniť ho môžeš aj v ponuke pri pauze, platí od ďalšieho návratu na štart.

### Freestyle v meste
Mesto je plné miest na freestyle. Všetko, čo vyzerá ako otvor, je naozaj voľné, zavreté veci vidno (sklo, dosky, plech).

| Kde | Čo tam je |
|---|---|
| **Container yard**, severozápad | stojaca pneumatika z nakladača, cez ktorú sa dá preletieť, tunel z kontajnerov s dierou v streche, štrbina medzi kontajnermi, brána, kontajner visiaci na žeriave; na streche vedľa veľký nápis na slalom pomedzi stĺpy |
| **North estate**, **West estate**, **South estate** | prejazdy cez paneláky tri poschodia vysoké, mosty medzi domami, ihrisko bez sietí, detské ihrisko tesne nad zemou, otvorené sušiarne na strechách |
| **South estate** | svetlík: tri plošiny s dierami nad sebou, pád z 36 m medzi domami |
| **Lift tower**, severovýchod | otvorená výťahová veža na pády a domy podopreté trámami na slalom |
| **Warehouses** pri kanáli | plechové mosty v úzkej uličke (tretím sa dá preletieť aj dnu), dopravník s jazdným pruhom z oboch strán, uhoľný most ponad vodu |
| kanál | zdvihnuté stavidlo (popod aj ponad), potrubie s oblúkom pred Miller's yard |
| **Old chapel** a kostol | kaplnka bez strechy s okrúhlym oknom, zvyšok krížovej chodby so štyrmi oblúkmi na slalom, prelety popod oporné oblúky |
| **Ruined house** v Long yard | poschodový dom bez strechy, garáže s vybúranými stenami a dierou v streche |
| dvory | pavlače a silá, arkády, sklená strecha s dierami, preliezačka, skleník, rámy s plátnom |
| strechy | vodojem a otvorená strojovňa výťahu v jednej línii, pergola, kruhy, koruna na veži, solárne strechy na parkovisku, žeriavik nad hranou strechy (odtiaľ dole stenou rovno do točeného tunela), lávka umývačov okien |
| mosty | presklený most nad ulicou a lávka nad železnicou, oba s vybitými oknami uprostred; vletíš do nich z otvoreného konca, na druhom sú zavreté dvere |
| ďalej | pódium na námestí s dierou v streche, točený tunel z rámov, rúry a kôš z ocele na stavbe, dvojposchodová hala v hrubej stavbe, ružové oblúky v parku, návestidlá nad železnicou |

Každý otvor sa ráta aj v minihre **Trick run** (body za „Through …“).

### Stará továreň
Pri komíne stojí opustená zlievareň: hala s galériami a žeriavom, veža so schodiskom, kotolňa, potrubný most a komín, ktorým sa dá preletieť. Sú v nej bežné prvky na indoor triky: okná a diery v stenách a streche, stĺpy na slalom, zavesená pneumatika a obruč, reťaze, rúry, úzke medzery, zvislé šachty na pády. Vo **Free flight** vyber v meste štart **Old foundry** a si priamo v jej bráne. Okolo areálu je plot: mreže od ulice, betónové dosky z juhu, pletivo z východu a zo severu. Je v ňom sedem otvorov (otvorené brány, vystrihnuté pletivo, chýbajúce dosky), takže pretekom ani príletom z ulice nestojí v ceste.

## Záznamy letov (Replays)
Každý let sa nahráva sám. Po lekcii, pretekoch a minihre ho pozrieš tlačidlom **Watch the replay**, voľný let z ponuky pri pauze. Posledných osem letov ostáva v **Replays**, kým hru nezavrieš. Čo si chceš nechať, ulož cez **Save this flight** (v prehrávaní **F**).

| Pohľad | |
|---|---|
| **1 Goggles** | to, čo videl pilot |
| **2 Action camera** | kamera na drone so stabilizovaným obrazom |
| **3 Behind** | za dronom |
| **4 Around** | krúži okolo drona, dá sa ňou otáčať |
| **5 Beside** | pevné miesta vedľa trasy |
| **6 Mixed** | strieda predchádzajúce ako v zostrihu |
| **7 Free** | kameru ovládaš sám, 3D myšou, ovládačom alebo klávesmi |

| Kláves | |
|---|---|
| medzerník | prehrať, zastaviť |
| vľavo, vpravo | o 5 s (v pohľade Free **J**, **L**), čiarka a bodka po jednom obrázku |
| hore, dole | rýchlosť (v pohľade Free **+**, **−**) |
| C, 1 až 7 | pohľad |
| I, O | začiatok a koniec časti pre video |
| **V** | uložiť ako video |
| F | uložiť záznam |
| H, Esc | skryť lištu, späť |

**Video:** vyber pohľad a rýchlosť, prípadne časť cez I a O, a stlač V. Vznikne MP4 (1920 × 1080, 60 obrázkov za sekundu, so zvukom) v priečinku `Videos\Prop Wash`. Uložené lety sú malé súbory, ktoré vie prehrať len táto hra; video otvoríš kdekoľvek.

## Drony
V **Drone** si vyberieš jeden zo šiestich modelov a jednu zo štyroch farieb. Lietajú všetky rovnako, mení sa len vzhľad, takže časy a medaily platia pre každý.

## Tlačidlá
| 3D myš | Klávesnica | |
|---|---|---|
| 1 | 1, 2, 3 | Acro, Angle, Free |
| 2 | C | kamera: z drona, za dronom, zo zeme; vo Free rýchlosť 4, 12 alebo 35 m/s |
| 3 | medzerník | znova do vzduchu (aj po náraze); vo Free vyrovná horizont; v Air mail pustí balík |
| 4 | R | späť na štart s novou batériou; v lekcii, pretekoch a minihre odznova |
| Menu | Esc | ponuka |
| | T | plyn ostáva / stred je visenie |
| | M, F11 | stlmiť zvuk, celá obrazovka |

Bez 3D myši: šípky posúvajú, PageUp a PageDown zdvih, W/S a A/D náklon, Q/E otočenie.

Po náraze, po ponuke a po zmene ovládania dron čaká, kým čiapku alebo páčky pustíš. V ponuke sa pohybuješ posúvaním čiapky, jej zatlačenie nadol je Enter.

## Xbox ovládač
Rozloženie je ako na FPV vysielačke, **Mode 2**:

| | Acro a Angle | Free |
|---|---|---|
| **ľavá páčka** hore, dole | plyn (v Angle výška) | hore, dole |
| **ľavá páčka** do strán | otáčanie (yaw) | otáčanie |
| **pravá páčka** hore, dole | náklon dopredu, dozadu (pitch) | dopredu, dozadu |
| **pravá páčka** do strán | náklon do strán (roll) | do strán |
| LT, RT | | pohľad dole, hore |

| Tlačidlo | |
|---|---|
| **A** alebo **RB** | znova do vzduchu; vo Free vyrovná horizont; v Air mail pustí balík |
| **X** | Acro, Angle, Free |
| **Y** alebo **LB** | kamera; vo Free rýchlosť |
| **View** | späť na štart; v lekcii, pretekoch a minihre odznova |
| **Menu** | ponuka (v nej **A** potvrdí, **B** ide späť) |
| krížový ovládač hore | plyn ostáva / stred je visenie |

- Páčka plynu sa na Xbox ovládači vracia do stredu, preto stred znamená visenie. Celkom dole je plyn vypnutý.
- **Plyn ako na vysielačke:** Settings, Steering, *Throttle stick* na *Transmitter*. Plyn je presne tam, kde je páčka: dole 0 %, v strede 50 %, hore 100 %; držíš ju sám. Po štarte ju daj najprv celkom dole, po pauze a po návrate do vzduchu prejdi páčkou cez nastavený plyn, až potom ju dron počúva. Platí v Acro aj Angle (tam potom výšku nedrží dron), okrem lekcií v Angle.
- V Angle nastavuje pravá páčka náklon, nie rýchlosť. Po pustení sa dron vyrovná a zabrzdí.
- Netreba nič prepínať: hra poslúcha to, čoho sa dotkneš, a podľa toho zmení aj texty a obrázok dole. V lekciách tak vidíš, kam patria obe páčky.
- Mŕtvu zónu a **expo** (jemnosť okolo stredu) aj citlivosť páčok zmeníš v nastaveniach, časť Steering. Keď ovládač počas letu odpojíš, hra sa zastaví.

## RC vysielačka
Hra pozná bežné RC vysielačky, ktoré sa k počítaču hlásia cez USB ako joystick: **RadioMaster, Jumper, TBS, FrSky** a ďalšie s EdgeTX alebo OpenTX, aj **BetaFPV, DJI, FlySky, Futaba, Spektrum** a USB prijímače pre simulátory.

1. Zapni vysielačku a pripoj ju káblom. S EdgeTX vyber na jej displeji **USB Joystick (HID)**.
2. Vysielačka s EdgeTX alebo OpenTX lieta hneď, v bežnom poradí kanálov AETR (roll, pitch, plyn, yaw).
3. Inú vysielačku, iné poradie kanálov alebo prepínače nastavíš raz: **Controls**, záložka **RC transmitter**, **Calibrate**. Hra ťa prevedie pohybmi páčok a prepínačov, prepínače sa dajú vynechať. Pamätá si to pre každú vysielačku zvlášť.

- Plyn je presne tam, kde je páčka: dole 0 %, hore 100 %, nevracia sa sám. Pred štartom ju daj celkom dole.
- Na prepínače sa dá dať: znova do vzduchu, ponuka, späť na štart, kamera a spôsob ovládania. V ponuke sa pohybuješ pravou páčkou.
- Mŕtvu zónu a expo má vysielačka v nastaveniach vlastné (**Steering**). Keď ju počas letu odpojíš, hra sa zastaví.
- Záložka RC transmitter ukazuje naživo všetky kanály, takže hneď vidíš, čo z vysielačky prichádza.

## Okuliare Meta Quest 2
Hra posiela obraz priamo do headsetu cez OpenXR a správa sa ako FPV okuliare: okolo je tma a pred očami máš obrazovku, ktorá ide s hlavou. Ponuky a záznamy sú na veľkej obrazovke, ktorá stojí v priestore.

**Raz na začiatku:**
1. Na počítač nainštaluj **Meta Horizon Link** a prihlás sa v ňom účtom z headsetu.
2. V jeho nastaveniach otvor **General** a pri **OpenXR Runtime** ho nastav ako aktívny. Ak tam tá voľba nie je, v časti **Developer** najprv zapni **Developer Runtime Features**.
3. Tam isto, v časti **General**, povoľ **Unknown Sources** (programy mimo obchodu Mety). Bez toho headset hru nezobrazí. Na povolenie sa môže spýtať aj samotný headset pri prvom spustení.

**Pred každým lietaním:**
1. Pripoj Quest káblom USB-C (aspoň 5 Gb/s), alebo cez Wi-Fi 5 GHz ako **Air Link**. Kábel má menšie oneskorenie.
2. V headsete spusti **Link**.
3. V hre otvor **Settings**, záložku **Goggles**, a vyber **Start in the headset**. Hra sa zavrie a otvorí sa znova v headsete.

Namiesto programu od Mety sa dá použiť aj Steam Link so SteamVR alebo Virtual Desktop, aktívnym OpenXR musí byť vždy ten, ktorý používaš.

- Lieta sa 3D myšou, Xbox ovládačom alebo vysielačkou ako doteraz. Ovládače z headsetu sa nepoužívajú. Ak lietaš klávesnicou, okno hry musí byť aktívne (klikni doň).
- Na monitore beží ten istý obraz.
- Keď headset zložíš, hra sa zastaví. Keď sa spojenie preruší, pokračuje v okne na monitore.
- **Width** je šírka obrazovky: skutočné okuliare majú 44 až 54°, väčšia je skôr kino. **Place: In the room** ju nechá stáť v priestore, keď sa obzeráš.
- Keď obraz trhá, použi kábel namiesto Wi-Fi. Ak ho nemáš, pripoj počítač k routeru sieťovým káblom, aby bol na Wi-Fi iba headset. Potom skús znížiť **Graphics quality**. Notebook nechaj v zásuvke, z batérie je grafika pomalšia.
- Späť na monitor: **Back to the monitor** na tej istej stránke. Bežné spustenie hry ide vždy na monitor.

### Displej ako v okuliaroch
V headsete vidíš údaje tak, ako ich do obrazu píše letový ovládač s Betaflightom. Na stránke **Goggles** ich položkou **As in FPV goggles** zapneš aj na monitore (**Always**) alebo celkom vypneš (**Never**).

| Kde | Čo to je |
|---|---|
| vľavo hore | názov drona a režim: ACRO alebo ANGL |
| hore v strede | kompas, pod ním šípka domov a vzdialenosť od štartu |
| vpravo hore | LQ je kvalita spojenia v %, pod ním sila signálu v dBm |
| v strede | stred obrazu a umelý horizont, naľavo rýchlosť, napravo výška a stúpanie |
| vľavo dole | napätie batérie, napätie článku, prúd, spotrebované mAh |
| vpravo dole | plyn v %, čas od zapnutia, čas letu |
| celkom dole | riadok samotných okuliarov: kanál, dátový tok, oneskorenie, snímky za sekundu |

Po pristátí sa na chvíľu ukáže štatistika letu. S obrazom **Analog** sú písmená väčšie a v strede obrazu, ako v starších okuliaroch.

## Výkon drona a citlivosť (Settings)
Nastavenia majú štyri časti. Všetko začína na doterajších hodnotách, **Reset all settings** ich vráti.

**Drone:** ako dron letí. Vpravo hneď vidíš, čo zmena spraví: ťah k hmotnosti, plyn vo visení, najvyššiu rýchlosť a výdrž batérie.

| Nastavenie | Rozsah | Bežne |
|---|---|---|
| **Power**, ťah pri plnom plyne | 40 až 150 % | 100 % |
| **Weight**, hmotnosť s batériou | 450 až 1200 g | 680 g |
| **Turn rate, flip and roll** (Acro) | 200 až 1000 °/s | 600 °/s |
| **Turn rate, yaw** (Acro) | 100 až 700 °/s | 360 °/s |
| **Speed** (Angle) | 30 až 110 km/h | 72 km/h |
| **Most tilt**, najväčší náklon (Angle) | 25 až 60° | 55° |

- Keď je dron príliš divoký, skús najprv Power 60 až 70 %.
- Hmotnosť a výkon nad 100 % platia len vo voľnom lete. Lekcie, preteky a minihry majú bežnú hmotnosť a najviac bežný výkon, aby sa časy a medaily dali porovnávať. Nižší výkon platí všade.

**Steering:** citlivosť každého pohybu zvlášť, pre 3D myš (náklon, otočenie, zdvih, posun) aj pre ovládač (pravá páčka, otáčanie, plyn). K tomu mŕtva zóna a jemnosť okolo stredu. Graf ukazuje, koľko stupňov za sekundu dostaneš pri štvrtine, polovici a plnom pohybe.

**Picture, world, sound:** kamera, vietor, poškodenie, preteky, zvuk a kvalita obrazu.

**Goggles:** headset a displej ako v okuliaroch.

## Turtle mode
Keď po náraze ležíš hore nohami, nemusíš hneď začínať znova:
1. Pusti čiapku alebo páčky do stredu.
2. Nakloň čiapku (na ovládači pravú páčku) na niektorú stranu. Dva motory sa roztočia opačne a dron sa preklopí.
3. Keď stojí na nohách a je v pokoji, je znova pripravený. Pridaj plyn a leť ďalej.

Čím viac nakloníš, tým silnejšie sa preklápa. Keď nemá miesto, skús inú stranu. S odlomenou vrtuľou, vo vode a bez signálu to nejde, vtedy pokračuj tlačidlom 3.

## Čo treba vedieť pri lietaní
- Kým stojíš na zemi, vidíš z kamery hlavne oblohu: je naklonená o 25° nahor, aby si pri rýchlom lete videl dopredu. Uhol zmeníš v nastaveniach.
- Keď klesáš priamo dolu, dron padá do vlastného vírenia (**prop wash**), trasie sa a stráca ťah. Najviac to cítiť, keď pád prudko zachytíš plynom. Pomôže letieť zároveň dopredu.
- Bez plynu reaguje dron mäkšie, s plynom ostrejšie, ako skutočný. V prudkom manévri preto plyn celkom neuberaj.
- Za domami a stromami fúka slabšie, ale nepokojnejšie. Vietor sa zapína v nastaveniach, na začiatku je bezvetrie.
- Dron s odlomenou vrtuľou, ktorý ostane na zemi, sa ráta ako havária: pokračuješ tlačidlom 3.
- Batéria vydrží vo visení asi 10 minút, pri rýchlom lietaní len pár minút.
- Na lúke signál slabne od 230 m a za stromami, v meste od 290 m. Okolo 400 m sa stratí a motory sa vypnú.

## Obraz
Kvalitu vyberie hra pri prvom spustení podľa grafiky, v nastaveniach ju zmeníš. Pomáha napájanie zo siete a výkonný režim v OMEN Gaming Hub.

## Tlačidlá 1 až 4 a Menu otvárajú okná 3Dconnexion?
Raz spusti v PowerShelli `tools\3dx-buttons-in-game.ps1`. Vypne ich len v tejto hre, `-Undo` to vráti.

---
Hra je postavená na [Godot Engine](https://godotengine.org/license) (licencia MIT). Písma a ich licencie sú vo `FONTS.txt`.
