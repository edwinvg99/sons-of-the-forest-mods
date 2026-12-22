# Herramientas / Tools

[← Inicio](../README.md) · [Home](../README.en.md)

Programas en Python que preparan los datos de los mods fuera del juego. Usan NumPy, SciPy y Pillow; los que dibujan o reparten pesos corren dentro de Blender.
Son herramientas de trabajo hechas a la medida de estos modelos: enseñan el proceso, no son un programa listo para cualquier animal.

*Python scripts that prepare the mods' data outside the game. They use NumPy, SciPy and Pillow; the ones that render or assign weights run inside Blender. They are tailor-made for these models: they show the process and are not a ready-made converter.*

| Carpeta / Folder | Qué hace | What it does |
|---|---|---|
| [`horse/`](horse) | Convierte el caballo, mide su andar y la altura de la silla | Converts the horse, measures its gaits and the saddle height |
| [`dog/`](dog) | Aligera la malla, crea el esqueleto y el pelo, y le pasa los movimientos del lobo | Lightens the mesh, creates skeleton and fur, and transfers the wolf's movements |
| [`coats/`](coats) | Pinta los pelajes según la posición 3D de cada punto | Paints the coats from each point's 3D position |
| [`glow-rings/`](glow-rings) | Mide el cuello y las patas y crea el collar y las bandas de luz | Measures neck and legs and creates the glowing collar and bands |
| [`skins/`](skins) | Genera los camuflajes con ruido y geometría, sin costuras | Generates the seamless weapon skins from noise and geometry |

Los modelos originales no vienen aquí: ver [CREDITS.md](../CREDITS.md). / The original models are not included: see [CREDITS.md](../CREDITS.md).
