# Optimar 100 em 3D: demonstração de calibração de relógio comparador

Simulação apenas. Nenhuma das duas versões abre porta serial nem fala com o Optimar real.

## O que a demonstração faz

1. A pinola sobe até tocar o fuso do relógio (pré-carga 0,5 mm) e o relógio é zerado no início da faixa.
2. **Subida (A):** 41 pontos de 0 a 10 mm, a cada 0,25 mm. Cada ponto usa a aproximação de um lado só do optimar.exe: movimento rápido até 80 % do caminho e chegada lenta ao ponto. Depois espera estabilizar e lê o relógio (resolução 0,5 µm).
3. Passa 0,3 mm do fim para inverter o sentido. **Descida (B):** os mesmos pontos, de 10 a 0 mm.
4. **Repetibilidade:** 5 aproximações ao ponto 5 mm.
5. Calcula fe (erro de indicação na subida), fges (subida e descida), fu (histerese) e fw (repetibilidade) e compara com a DIN 878 para 10 mm / 0,01 mm: 15 / 17 / 3 / 3 µm (linha 4 da tabela do DIN.dll do Precimar, ver `PRECIMAR_ICM_TABELAS_NORMAS.md`).
6. Mostra a curva de desvio e o certificado (APROVADO ou REPROVADO), com a tabela de pontos e exportação CSV.

O relógio simulado tem erro de engrenagem (1 volta), erro lento, inclinação, histerese e ruído. "Relógio bom" fica dentro da norma, e "Relógio desgastado" sai dela. ft (erro parcial em 0,1 mm) não é calculado, porque exigiria pontos a cada 0,01 mm.

## three.js (`threejs/index.html`)

Arquivo único: abra no Chrome ou Edge com dois cliques. Precisa de internet na primeira abertura, porque a biblioteca three.js 0.170 vem do CDN jsDelivr.

- Botões: iniciar, pausar e reiniciar; escolha do relógio; velocidade de 1× a 20×; câmeras Geral, Relógio e Contato.
- Mouse: botão esquerdo gira, direito desloca, roda dá zoom.
- No fim abre o certificado, com botões Imprimir (ou salvar em PDF) e Baixar CSV.

## Unity (`unity/Assets/Optimar3D/`)

São 5 scripts C# que montam tudo com primitivas: nada para arrastar na cena e nenhum pacote extra.

| Script | Função |
|---|---|
| `OptimarBootstrap.cs` | Ao apertar Play, cria a máquina, a câmera e a interface em qualquer cena |
| `OptimarModel.cs` | Modelo 3D (base, painel, coluna, braço, pinola, relógio com ponteiros) e animação |
| `OptimarCalibration.cs` | Sequência de medição, relógio simulado, cálculo DIN 878 e CSV |
| `OptimarUI.cs` | Painel, curva de desvio e certificado (IMGUI) |
| `OrbitCamera.cs` | Câmera: botão direito gira, meio desloca, roda dá zoom |

Como rodar:

1. Instale o Unity Hub e uma versão do Unity 2022.3 LTS ou Unity 6.
2. No Hub, crie um projeto **3D (Built-in)** ou **3D (URP)**.
3. Copie a pasta `unity/Assets/Optimar3D` para a pasta `Assets` do projeto.
4. Se o projeto usa o novo Input System (padrão do Unity 6): Edit > Project Settings > Player > Active Input Handling = **Both**. A câmera usa o `Input` antigo.
5. Abra qualquer cena e aperte **Play**.

Para gerar um .exe: File > Build Settings > Build. Num build os shaders podem ser removidos: se a máquina aparecer rosa, adicione "Standard" (ou "Universal Render Pipeline/Lit") em Project Settings > Graphics > Always Included Shaders.

Os scripts Unity não foram compilados aqui (não há Unity no ambiente onde foram escritos). Se o console mostrar algum erro ao importar, mande a mensagem.
