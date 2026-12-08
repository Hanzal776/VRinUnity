# Popis práce: Střelnice ve VR (zbraň + terč + body)

## Zadání
Hráč ve VR může vzít zbraň do ruky, střílet do terče a za zásahy dostává body.

## Co bylo uděláno
Ve scéně už byly modely `zbran` a `terc` (`Assets/Models`). Byly doplněny skripty,
které z nich dělají funkční hru:

| Soubor | Účel |
|---|---|
| `Assets/Scripts/Weapon.cs` | Po uchopení zbraně (`XRGrabInteractable`) vystřelí spoušť paprsek (`Physics.RaycastAll`) z hlavně. Hlídá rychlost střelby (cooldown), vibruje ovladačem, zanechá značku zásahu a volitelně přehraje zvuk. |
| `Assets/Scripts/Target.cs` | Terč. Podle vzdálenosti zásahu od středu přidělí 1–10 bodů (střed = 10). |
| `Assets/Scripts/ScoreManager.cs` | Singleton, který drží body a počet výstřelů a zobrazuje je v textu (TextMeshPro). |
| `Assets/Scripts/Editor/ShootingRangeSetup.cs` | Menu **Tools → Střelnice → Nastavit scénu**, které komponenty automaticky přidá na objekty ve scéně. |

## Postup (jak se k tomu přišlo)
1. **Analýza projektu** – Unity 6, URP, OpenXR, XR Interaction Toolkit 3.6.1 (Meta Quest 3).
   Existující skripty (`VRModelAdapter`, `AutoFitCollider`) už řeší uchopení a velikost modelů,
   proto byly znovu použity.
2. **Návrh** – zbraň = uchopitelný objekt, který při stisku spouště (událost `activated`) střílí
   hitscan paprskem; terč = objekt s colliderem, který spočítá body; `ScoreManager` = jedno místo pro skóre.
3. **Implementace skriptů** – viz tabulka výše.
4. **Automatické nastavení scény** – editorový skript najde `zbran` a `terc`, přidá `VRModelAdapter`
   (ten sám doplní Rigidbody, BoxCollider, XRGrabInteractable) + `Weapon`; terči collider + `Target`;
   nad terč vytvoří tabuli `ScoreBoard`.

## Jak to použít
1. Otevřít projekt v Unity a počkat na kompilaci.
2. **Tools → Střelnice → Nastavit scénu**, uložit scénu (Ctrl+S).
3. Spustit (Play / Quest Link / Build and Run), vzít zbraň a stisknout spoušť.

## Ladění
- Střílí na špatnou stranu → `Weapon.Local Shoot Direction` (např. `(0,0,-1)`) nebo přiřadit `Muzzle`.
- Zbraň je moc velká/malá → `VRModelAdapter.Target Size`.
- Špatně vychází body → `Target.Radius`.

## Stav
Skripty zatím nebyly otestovány v běžícím Unity ani na brýlích – je potřeba ověřit směr střelby a velikost modelů.
