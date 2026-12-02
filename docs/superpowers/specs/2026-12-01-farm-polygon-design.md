# Área da fazenda como polígono — design (pequena mudança)

## Intenção
Hoje a fazenda é só um ponto (centro do mapa + zoom), sem tamanho real. O usuário quer marcar a fazenda como a garagem: tocar nos cantos, ver um polígono cinza escuro e ver a área total.

## Objetivos
- Botão "Selecionar fazenda" com o mesmo fluxo da garagem (tocar cantos, arrastar pontos, Salvar área / Desfazer / Cancelar).
- Polígono cinza escuro (traço e preenchimento semitransparente) sempre visível no mapa depois de salvo.
- Card "Resumo da propriedade" mostra a área total em hectares.

## Não-objetivos
- Validar garagem dentro da fazenda (são áreas independentes, decisão do usuário).
- Mudar a lógica atual da garagem.

## Anti-objetivos
- Quebrar o clima da tela inicial (`FarmLatLng()`) ou "Ir para minha fazenda".
- Perder a localização de quem só tem o ponto salvo.

## Abordagens consideradas
- **A. Polígono substitui o ponto (escolhida):** reaproveita o padrão da garagem; centroide grava `farm_lat/lng`; compatível com pontos antigos.
- B. Ponto + polígono juntos: dois jeitos de definir a fazenda, confuso.
- C. Generalizar garagem em "áreas": mais limpo, mas mexe no que já funciona.

## Design
- WebView (`MapHtmlTemplate` em `MainActivity.cs`): nova camada de polígono da fazenda (`F`), funções `agroFarmLoad/Edit/Undo/Get/Fit`, cor cinza escuro (`#37474F`). Clique no mapa adiciona ponto à camada ativa (fazenda ou garagem, nunca as duas ao mesmo tempo).
- Prefs `agrosens_map`: nova chave `farm_polygon` (JSON `[[lat,lng],...]`, mesmo formato da garagem, mínimo 3 pontos). Ao salvar, `farm_lat/lng` = centroide e `farm_zoom` = zoom atual; o mapa enquadra o polígono com fitBounds.
- Área em m² calculada em C# (projeção equiretangular local + fórmula do polígono/shoelace), exibida em ha com 2 casas. Texto: "Área da fazenda: X,XX ha" ou "não definida".
- UI: `CriarBotoesCabecalhoMapa` ganha modo `_mapFazenda`; botão "Salvar localização" (primeira vez) e item de menu "Alterar localização" passam a abrir esse modo. A mira central deixa de ser usada. `fragment_map.xml` ganha um `TextView` para a área.
- Compatibilidade: sem `farm_polygon` mas com `farm_lat`, tudo funciona como antes; área "não definida".

## Fica para quem constrói
Nome exato dos ids/strings, ajuste fino de cores/opacidade, testes manuais no emulador.
