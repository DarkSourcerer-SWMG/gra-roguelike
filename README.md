# Sharp Shooter

Strzelanka FPS zrobiona w Unity 6 (URP).

---

## Wymagania

| Narzędzie | Wersja | Uwagi |
|---|---|---|
| [Unity Hub](https://unity.com/download) | najnowsza | |
| Unity Editor | **6000.0.77f1** (Unity 6 LTS) | Musi być dokładnie ta wersja. Inna może przebudować lub zepsuć projekt. |
| [Git](https://git-scm.com/downloads) | 2.30+ | Musi być w `PATH`. Unity potrzebuje go też do pobrania pakietu z Gita (patrz niżej). |
| [Git LFS](https://git-lfs.com/) | 3.x | **Wymagany.** Tekstury, modele, dźwięki i fonty są trzymane w LFS. |
| IDE (opcjonalnie) | Visual Studio 2022 / Rider / VS Code | Do edycji skryptów C#. |

---

## Setup krok po kroku

### 1. Zainstaluj Git LFS (raz na komputer)

```bash
git lfs install
```

> Jeśli pominiesz ten krok, zamiast tekstur i modeli dostaniesz małe pliki tekstowe („pointery”).
> W Unity będą wtedy różowe materiały i brakujące modele.

### 2. Sklonuj repozytorium

```bash
git clone https://github.com/DarkSourcerer-SWMG/Sharp-Shooter.git
cd Sharp-Shooter
git lfs pull
```

Repozytorium jest prywatne, więc potrzebujesz do niego dostępu. Przy pierwszym klonowaniu Git poprosi o zalogowanie się do GitHuba.

> **Ścieżka:** unikaj bardzo długich ścieżek i polskich znaków w nazwach folderów (np. `C:\Projekty\Sharp-Shooter` jest OK).

### 3. Zainstaluj odpowiednią wersję Unity w Unity Hub

1. Otwórz **Unity Hub** i przejdź do zakładki **Installs**.
2. Kliknij **Install Editor**.
3. Znajdź **Unity 6 (6000.0.77f1)**:
   - Jeśli nie ma jej na liście **Official releases**, otwórz zakładkę **Archive** i kliknij link do archiwum (download archive),
     albo wejdź na https://unity.com/releases/editor/archive i kliknij **Install** (otworzy Unity Hub) przy wersji `6000.0.77f1`.
4. W kroku **Add modules** zaznacz:
   - **Microsoft Visual Studio Community 2022** (jeśli nie masz jeszcze żadnego IDE),
   - **Windows Build Support (IL2CPP)** (opcjonalnie, potrzebne tylko do buildów IL2CPP; zwykły build Mono pod Windows jest wbudowany).
5. Poczekaj, aż instalacja się skończy.

> Nie masz jeszcze tej wersji? Unity Hub i tak wykryje jej brak w kroku 4 i zaproponuje instalację.

### 4. Dodaj projekt do Unity Hub

1. W Unity Hub przejdź do zakładki **Projects**.
2. Kliknij strzałkę obok **Add**, a potem **Add project from disk**.
3. Wskaż **główny folder repozytorium** (ten, w którym są `Assets/`, `Packages/` i `ProjectSettings/`), a nie podfolder `Assets`.
4. Projekt pojawi się na liście. W kolumnie **Editor version** powinno być `6000.0.77f1`.
   - Jeśli widzisz ikonę ostrzeżenia, kliknij ją i wybierz **Install Version 6000.0.77f1**.
   - **Nie** wybieraj innej wersji edytora i nie potwierdzaj „Change version / Upgrade”.

### 5. Pierwsze otwarcie

1. Kliknij projekt na liście.
2. Pierwsze otwarcie trwa **kilka do kilkunastu minut**. Unity generuje folder `Library/`, importuje assety, kompiluje shadery i pobiera pakiety. To normalne.
3. Unity pobiera pakiety z `Packages/manifest.json`, w tym jeden z Gita:
   - `com.coplaydev.unity-mcp` (MCP for Unity, narzędzie edytorowe z `https://github.com/CoplayDev/unity-mcp`).
   - Jeśli zobaczysz błąd w stylu *"No 'git' executable was found"*, zainstaluj Git, dodaj go do `PATH`, **zrestartuj Unity Hub** i otwórz projekt ponownie.
   - Pakiet nie jest potrzebny do grania. Jeśli sprawia problemy, usuń go przez **Window → Package Manager** albo usuń jego linię z `Packages/manifest.json`.
4. Jeśli Unity zapyta o **Safe Mode** z powodu błędów kompilacji, wybierz **Ignore** i sprawdź konsolę. Zwykle chodzi o pakiet, który nie zdążył się pobrać.
5. Jeśli pojawi się pytanie o włączenie nowego **Input System** / restart edytora, potwierdź (**Yes**).

### 6. Uruchomienie gry

1. W oknie **Project** otwórz scenę startową `Assets/Scenes/Menu/MainMenu.unity`.
2. Wciśnij **Play** ▶.

Sceny w Build Settings (**File → Build Profiles**), w kolejności:

| # | Scena | Opis |
|---|---|---|
| 0 | `Assets/Scenes/Menu/MainMenu.unity` | Menu główne (scena startowa) |
| 1 | `Assets/Scenes/Menu/Hub.unity` | Hub |
| 2 | `Assets/Scenes/DeadWorld.unity` | Poziom |
| 3 | `Assets/Scenes/Main.unity` | Poziom |
| 4 | `Assets/Scenes/Spaceship.unity` | Poziom |

Sceny testowe są w `Assets/Scenes/Dev/` (`Sandbox`, `GeneratorTest`, `RoomWorkshop`).

### 7. Konfiguracja IDE (opcjonalnie)

**Edit → Preferences → External Tools → External Script Editor**: wybierz Visual Studio / Rider / VS Code.
Pliki `.sln` i `.csproj` nie są w repo. Unity generuje je samo (przycisk **Regenerate project files** w tym samym oknie).

---

## Sterowanie (klawiatura + mysz)

| Akcja | Klawisz |
|---|---|
| Ruch | `W` `A` `S` `D` / strzałki |
| Rozglądanie | Mysz |
| Strzał | Lewy przycisk myszy |
| Zmiana broni | Kółko myszy |
| Przeładowanie | `R` |
| Skok | `Spacja` |
| Sprint | `Lewy Shift` |

Obsługiwany jest też pad (Xbox / PS4).

---

## Struktura projektu

```
Assets/
├── Animations/            animacje i animatory
├── Art/, Materials/, Models/, Textures/, Shaders/
├── Imported Assets/       zewnętrzne paczki (StarterAssets, GDTV, SimpleFX, 3D Retro Plumbing & Wiring)
├── Prefabs/               prefaby (pokoje, wrogowie, bronie…)
├── ProBuilder Data/
├── Resources/
├── Scenes/                sceny (Menu/, Dev/, poziomy)
├── Scriptable Objects/    dane broni itp. (WeaponSO)
├── Scripts/               kod gry (C#)
├── Settings/              URP, Input System, Volume Profile
└── TextMesh Pro/
Packages/                  manifest pakietów (Unity pobiera je automatycznie)
ProjectSettings/           ustawienia projektu
```

Foldery generowane lokalnie i **nie** commitowane: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `obj/`, `.vs/`, `*.csproj`, `*.sln`.

---

## Rozwiązywanie problemów

| Problem | Rozwiązanie |
|---|---|
| Różowe materiały / brak modeli i tekstur | Pliki LFS nie zostały pobrane. Uruchom `git lfs install` i `git lfs pull`, potem w Unity **Assets → Reimport All**. |
| `No 'git' executable was found` | Zainstaluj Git, dodaj do `PATH`, zrestartuj Unity Hub. |
| Błędy kompilacji po otwarciu | Poczekaj, aż Package Manager skończy pobierać pakiety. Jeśli nie pomaga: zamknij Unity, usuń folder `Library/` i otwórz projekt ponownie. |
| Hub proponuje upgrade wersji | Odmów i zainstaluj dokładnie `6000.0.77f1`. |
| Wszystko na różowo, nawet prymitywy | Sprawdź **Edit → Project Settings → Graphics**: powinien być przypisany URP asset z `Assets/Settings/` (`PC_RPAsset`). |

---

## Praca z Gitem

- Commituj zawsze pliki `.meta` razem z assetami. Bez nich Unity gubi referencje.
- Duże pliki binarne (png, fbx, wav…) idą automatycznie do LFS (`.gitattributes`).
- Sceny i prefaby to YAML. Unikaj równoczesnej edycji tej samej sceny przez dwie osoby.
