## Resumo

<!-- Explique o problema e a mudança em poucas frases. -->

## Propriedade Engine/Game

- [ ] `CCChaos.Engine` — mecanismo reutilizável
- [ ] `CCChaos.Game` — regra, conteúdo ou apresentação específica do jogo
- [ ] Scripts, build, CI ou documentação
- [ ] A Engine não referencia `CCChaos.Game`

<!-- Descreva por que a mudança pertence a esse projeto. -->

## Verificação

- [ ] Build Debug sem warnings/erros
- [ ] Build Release sem warnings/erros
- [ ] Testes focais executados
- [ ] Regressão relevante executada
- [ ] `--validate-content` executado quando conteúdo/caminhos mudaram
- [ ] Smoke gráfico executado quando aplicável

Comandos e resultados:

```text
Cole aqui somente resultados sanitizados.
```

## Compatibilidade e riscos

- [ ] Não altera save, formato de dados ou API pública
- [ ] Altera save/API; a migração e os testes estão descritos abaixo
- [ ] Altera conteúdo; a origem e a licença estão documentadas
- [ ] Limitações e verificações manuais pendentes estão descritas

<!-- Detalhe qualquer impacto em persistência, perfis, conteúdo, plataformas ou desempenho. -->

## Checklist

- [ ] O diff está limitado ao escopo do PR.
- [ ] Não há segredos, saves, perfis, dados pessoais, caches ou binários gerados.
- [ ] A documentação afetada foi atualizada.
- [ ] Assets novos são originais ou têm licença/proveniência documentada.
- [ ] Não afirmei aceite humano, suporte Windows/Android ou estabilidade de API sem evidência.
