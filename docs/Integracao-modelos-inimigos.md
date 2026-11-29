# Integração dos modelos e animações dos inimigos

Combinado para quem está fazendo os modelos 3D/animações dos slimes inimigos
(MeleeSlime, RangedSlime e Rei Slime). A IA, a física e o dano já estão prontos no
código; o modelo só troca o visual.

## Entrega
- Formato **FBX** (Unity 6, URP). Uma pasta por inimigo em `Assets/_Project/Art/Enemies/<Nome>/`.
- **Escala real em metros**, eixo Y para cima, frente em **+Z**.
- **Pivô no chão**, no centro da base do slime.
- Low poly estilizado (não voxel tipo Minecraft). Textura/cor base simples — o
  shader toon/translúcido de slime é aplicado no projeto (fase 6).
- Sem colliders no FBX (os colliders ficam no prefab).

## Tamanhos atuais (o modelo deve caber nisso)
| Inimigo | Collider | Corpo (aprox.) |
|---|---|---|
| MeleeSlime (laranja) | esfera raio 0.45 m | 1.05 × 0.85 × 1.05 m |
| RangedSlime (teal) | esfera raio 0.45 m | ~1 m, tem **boca** (de onde sai o vômito) |
| Rei Slime | esfera raio 2.4 m | 5.5 × 4.4 × 5.5 m |

## Animações (nomes dos clipes)
Todos os slimes se deslocam **pulando** (não andam).

| Clipe | Quando toca | Melee | Ranged | Rei |
|---|---|---|---|---|
| `Idle` | parado | ✔ | ✔ | ✔ |
| `Hop` | cada saltinho (curto, ~0.5 s, loop opcional) | ✔ | ✔ | ✔ |
| `Windup` | aviso antes do ataque (~0.55 s) | ✔ se enrola/encolhe | ✔ infla (~0.9 s) | — |
| `Attack` | arremessa o corpo / vomita | ✔ | ✔ | — |
| `Hit` | levou dano (curto) | ✔ | ✔ | ✔ |
| `Stunned` | atordoado/empurrado | ✔ | ✔ | — |
| `Death` | morre e **vira poça** | ✔ | ✔ | ✔ (cai e perde a forma) |
| `Vomit_Windup` / `Vomit` | Rei infla e vomita leques de projéteis | | | ✔ |
| `Explode_Windup` / `Explode` | Rei infla e explode em área | | | ✔ |
| `Crush_Windup` / `Crush_Jump` / `Crush_Land` | Rei salta e esmaga | | | ✔ |

Durações dos avisos estão no código (podem ser ajustadas para casar com a animação):
Rei — vômito 1.1 s, explosão 1.4 s, esmagar 0.9 s de preparo + 1.1 s de voo.

## Como liga no código (nós fazemos)
- O modelo entra como filho do objeto `Body` do prefab, no lugar da esfera.
- Um `Animator` no modelo; o script `SlimeEnemy` manda os parâmetros a partir
  da máquina de estados (Idle/Chase/Windup/Attack/Recover/Stunned) e dos ataques do Rei.
- O squash & stretch feito por código e a cor de aviso continuam por cima — por
  isso o material precisa ter a propriedade `_BaseColor` (URP Lit/toon padrão tem).
- Se preferir, mande só os FBX com os clipes que a gente monta o Animator Controller.
