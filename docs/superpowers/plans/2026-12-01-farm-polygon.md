# Área da fazenda como polígono — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Trocar o ponto da fazenda por um polígono cinza escuro marcado por toques, mostrando a área total em hectares.

**Architecture:** Cálculo geométrico puro (`GeoMath`) em arquivo sem dependência de Android, testável em um projeto xunit separado. O WebView (Google Maps JS) ganha uma camada `F` da fazenda espelhando a camada `G` da garagem. `MainActivity.cs` ganha o modo `_mapFazenda` espelhando `_mapGaragem`; salvar grava `farm_polygon` e o centroide em `farm_lat/lng`.

**Tech Stack:** C# net10.0-android, Google Maps JavaScript API em WebView, SharedPreferences `agrosens_map`, xunit (apenas no projeto de teste).

**Spec:** `docs/superpowers/specs/2026-12-01-farm-polygon-design.md`

## Global Constraints

- Cor do polígono da fazenda: cinza escuro `#37474F`, traço 2, preenchimento opacidade 0.35. Garagem continua laranja `#E65100`/`#FF9800`.
- Prefs `agrosens_map`: nova chave `farm_polygon`, JSON `[[lat,lng],...]`, mínimo 3 pontos (mesmo formato de `garage_polygon`).
- Ao salvar: `farm_lat`/`farm_lng` = centroide, `farm_zoom` = zoom atual; valores gravados com `CultureInfo.InvariantCulture`.
- Área exibida em hectares, 2 casas, vírgula decimal pt-BR: `Área da fazenda: 12,34 ha`; sem polígono: `Área da fazenda: não definida`.
- Fazenda e garagem independentes; a garagem não muda. Nunca as duas em modo de edição ao mesmo tempo.
- Quem só tem `farm_lat` (sem `farm_polygon`) continua funcionando; `FarmLatLng()` não muda.
- Textos de UI em português.

## Review Focus

- Polígono com menos de 3 pontos ao salvar: toast "Marque pelo menos 3 pontos...", nada gravado (Task 3).
- Pontos colineares: área 0,00 ha sem erro/NaN (Task 1).
- JSON de `farm_polygon` inválido nas prefs: tratado como "não definida", app não quebra (Task 3).
- Usuário legado só com ponto: clima e "Ir para minha fazenda" intactos, texto de área "não definida" (Task 3).
- Cancelar edição: polígono volta ao último salvo; salvar com 0 pontos remove a fazenda desenhada, mas mantém o ponto antigo (Task 3).

---

### Task 1: GeoMath + projeto de teste  *(Haiku)*

**Files:**
- Create: `Agrosens/Agrosens/Services/GeoMath.cs`
- Create: `Agrosens/Agrosens.Tests/Agrosens.Tests.csproj` (net10.0, xunit, `<Compile Include="..\Agrosens\Services\GeoMath.cs" Link="GeoMath.cs" />`)
- Create: `Agrosens/Agrosens.Tests/GeoMathTests.cs`

**Interfaces:**
- Produces (namespace `Agrosens.Services`, `public static class GeoMath`):
  - `double AreaHectares(IReadOnlyList<(double lat, double lng)> pts)` — 0 se `pts.Count < 3`.
  - `(double lat, double lng) Centroid(IReadOnlyList<(double lat, double lng)> pts)` — média aritmética dos vértices.
  - `string FormatHectares(double ha)` — pt-BR, 2 casas, ex.: `"12,34"`.
  - `List<(double lat, double lng)>? ParsePoints(string? json)` — `null` se JSON inválido ou formato errado; lista vazia para `"[]"`.

- [ ] **Step 1: Write failing tests** em `GeoMathTests.cs`:
  - `AreaHectares_QuadradoDe100m_Retorna1Ha`: quadrado de ~100 m × 100 m perto de lat -15.78 (delta lat 0.000899°, delta lng 0.000935°) → `Assert.InRange(ha, 0.98, 1.02)`.
  - `AreaHectares_MenosDe3Pontos_Retorna0`.
  - `AreaHectares_Colineares_Retorna0` (`Assert.Equal(0, ha, 6)`).
  - `Centroid_Quadrado_RetornaCentro`.
  - `FormatHectares_UsaVirgula` (`1.2345` → `"1,23"`).
  - `ParsePoints_Invalido_RetornaNull` (`"abc"`, `"[[1]]"`, `"{}"`); `ParsePoints_Vazio_RetornaListaVazia`; `ParsePoints_Valido_Retorna2Pontos` (`"[[-15.1,-47.2],[-15.2,-47.3]]"`).
- [ ] **Step 2: Run** `dotnet test Agrosens/Agrosens.Tests` — Expected: FAIL (GeoMath não existe).
- [ ] **Step 3: Implement** `GeoMath`: projeção equiretangular local (x = Δlng·cos(latMédia)·111320 m, y = Δlat·111320 m), shoelace em valor absoluto, m²/10000. `ParsePoints` com `System.Text.Json`, mesma validação de `ContarPontos`.
- [ ] **Step 4: Run** `dotnet test Agrosens/Agrosens.Tests` — Expected: todos PASS.
- [ ] **Step 5: Commit** `git add Agrosens/Agrosens/Services/GeoMath.cs Agrosens/Agrosens.Tests && git commit -m "feat: add GeoMath (area, centroid) with tests"`

---

### Task 2: Camada JS da fazenda no mapa  *(Haiku)*

**Files:**
- Modify: `Agrosens/Agrosens/MainActivity.cs:81-170` (`MapHtmlTemplate`)

**Interfaces:**
- Produces, no JS (`window.*`): `agroFarmLoad(arr)`, `agroFarmEdit(bool)`, `agroFarmUndo()`, `agroFarmClear()`, `agroFarmGet()` (retorna array de `[lat,lng]`), `agroFarmFit()`. Novo placeholder `__FARM__` (JSON de pontos, `[]` se nenhum).

- [ ] **Step 1: Implement** objeto `F = { pts, poly, marks, edit }` e `fRedraw()` espelhando `G`/`gRedraw()`, com cor `#37474F` (strokeColor, fillColor) e marcadores arrastáveis com `strokeColor: '#37474F'`. Refatorar `gRedraw` e `fRedraw` num helper único `drawLayer(L, style)` para não duplicar código.
- [ ] **Step 2: Implement** o listener de clique: se `F.edit` adiciona em `F.pts`, senão se `G.edit` em `G.pts`. Ao ligar `agroFarmEdit(true)`, desligar `G.edit` e vice-versa. Ordem de desenho: fazenda abaixo (zIndex 1), garagem acima (zIndex 2). Chamar `agroFarmLoad(__FARM__)` no fim de `initMap`.
- [ ] **Step 3: Verify** `dotnet build Agrosens/Agrosens/Agrosens.csproj -f net10.0-android` — Expected: build sem erros (o `.Replace("__FARM__", ...)` entra na Task 3; até lá o placeholder fica literal e só gera erro JS em runtime).
- [ ] **Step 4: Commit** `git commit -am "feat(map): add dark-grey farm polygon layer in map JS"`

---

### Task 3: Modo "Selecionar fazenda", salvar e mostrar área  *(Haiku; revisão Sonnet)*

**Files:**
- Modify: `Agrosens/Agrosens/MainActivity.cs` — campos (~linha 60-77), construção do HTML (~494-500), `SetupMapMenu` (~2979), `CriarBotoesCabecalhoMapa` (~3057), novos métodos junto de "Selecionar garagem" (~3124-3248); remover uso da mira em `EntrarModoSelecao`/`ConfirmarLocalizacao`/`SalvarLocalizacao`.
- Modify: `Agrosens/Agrosens/Resources/layout/fragment_map.xml` (novo `TextView` `@+id/mapAreaFazendaText` abaixo de `mapLocalizacaoSalva`, mesmo estilo de `mapGaragemText`).
- Modify: `Agrosens/Agrosens/Agrosens.csproj` só se `Services/GeoMath.cs` não for incluído automaticamente (deve ser).

**Interfaces:**
- Consumes: `GeoMath.AreaHectares/Centroid/FormatHectares/ParsePoints` (Task 1); `window.agroFarm*` e `__FARM__` (Task 2).
- Produces: `const string PrefFarmPolygon = "farm_polygon"`; `string _farmPolyJson`; `bool _mapFazenda`; `void AtualizarTextoFazenda()`; `void EntrarModoFazenda()`; `void SairModoFazenda(bool restaurar)`; `async void SalvarFazenda()`.

- [ ] **Step 1: Implement** layout + estado: campo `_mapAreaFazendaText`, `_farmPolyJson` lido de prefs (inválido → `"[]"`), `.Replace("__FARM__", _farmPolyJson)`, `AtualizarTextoFazenda()` usa `ParsePoints` + `AreaHectares` + `FormatHectares` (texto da seção Global Constraints).
- [ ] **Step 2: Implement** `EntrarModoFazenda`/`SairModoFazenda`/`SalvarFazenda` espelhando as da garagem: dica "Toque no mapa para marcar os cantos da fazenda. Arraste os pontos para ajustar."; `SalvarFazenda` exige ≥3 pontos; grava `farm_polygon`, centroide em `farm_lat/lng`, zoom atual via `agroGetView` (reaproveitar `TryParseMapJson`), atualiza `_farmLat/_farmLng/_farmZoom/_hasFarmLocation`, `AtualizarTextoFazenda()`, texto `mapLocalizacaoSalva`, chama `agroFarmFit()`. 0 pontos: se havia polígono, remove só `farm_polygon` (mantém `farm_lat/lng`); senão toast "Marque pelo menos 3 pontos no mapa.".
- [ ] **Step 3: Implement** botões: em `CriarBotoesCabecalhoMapa`, novo ramo `_mapFazenda` (Salvar área | Desfazer | Cancelar); "Salvar localização" (primeira vez) e `mapMenuAlterar` passam a chamar `EntrarModoFazenda`. Rótulos: "Selecionar fazenda" (primeira vez) e "Alterar fazenda" (menu). `SetupMapMenu` zera `_mapFazenda`. Entrar em fazenda sai da garagem e vice-versa. Remover `_mapSelecao`, `MapBtnSalvar_Click`, `ConfirmarLocalizacao`, `SalvarLocalizacao` e a mira se ficarem sem uso.
- [ ] **Step 4: Verify** `dotnet build Agrosens/Agrosens/Agrosens.csproj -f net10.0-android` — Expected: build sem erros nem warnings novos; `dotnet test Agrosens/Agrosens.Tests` — Expected: PASS.
- [ ] **Step 5: Manual** no emulador/dispositivo: (a) primeira vez: tocar 4 cantos, salvar, ver polígono cinza e área em ha; (b) reabrir o app: polígono e área persistem; (c) menu "Alterar fazenda" > Cancelar restaura; (d) salvar com 2 pontos mostra toast; (e) garagem continua laranja e independente; (f) tela inicial: clima carrega.
- [ ] **Step 6: Commit** `git commit -am "feat(map): farm polygon selection with area in hectares"`

---

### Task 4: Revisão final  *(Opus)*

- [ ] **Step 1:** Revisar o diff completo contra o spec e Review Focus (compatibilidade com usuário só-ponto, `FarmLatLng()` intacto, garagem sem regressão, sem código morto da mira).
- [ ] **Step 2:** `dotnet build` + `dotnet test` verdes; corrigir o que achar e commitar.

---

## Self-Review

- Cobertura do spec: botão/fluxo (T3), cinza escuro (T2), área em ha (T1+T3), centroide/clima (T3), compatibilidade (T3), garagem intocada exceto helper compartilhado (T2).
- Nomes consistentes entre tasks: `GeoMath.*`, `agroFarm*`, `__FARM__`, `PrefFarmPolygon`, `_mapFazenda`.
- Risco registrado: refatorar `gRedraw` em helper compartilhado (T2 Step 1) toca código da garagem; verificar manualmente (T3 Step 5e).
