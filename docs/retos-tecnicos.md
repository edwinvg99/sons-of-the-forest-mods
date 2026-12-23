# Retos técnicos

**Español** · [English](technical-challenges.md) · [← Inicio](../README.md)

Cinco problemas que no tenían una solución lista, y cómo quedaron resueltos.

## 1. Animales nuevos sin el editor de Unity

El juego está compilado con IL2CPP y no ofrece herramientas para agregar modelos. En vez de usar el editor de Unity, el modelo se convierte por fuera y el mod lo arma en memoria.

```mermaid
flowchart LR
  A[Modelo GLB] --> B[Python: ejes, escala y huesos]
  B --> C[Malla y animaciones .bin]
  B --> D[Texturas comprimidas .tex]
  C --> E[El mod crea malla, esqueleto y material]
  D --> E
  E --> F[Animal dentro del juego]
```

- **La velocidad sale de la animación.** [`pasos.py`](../tools/horse/pasos.py) mide a qué velocidad avanza el casco mientras está apoyado. El caballo se mueve a esa velocidad y las patas no patinan.
- **La perra se armó con dos animales.** El modelo del cuerpo no traía animaciones. Un esqueleto nuevo de 42 huesos recibe los movimientos de un lobo, y las patas se anclan al suelo con menos de 1 cm de error ([`traspasa.py`](../tools/dog/traspasa.py)).
- **Los pelajes se pintan en 3D.** El color depende de la posición de cada punto del cuerpo y no del mapa de la textura, así las manchas no se cortan en las costuras ([`pelajes.py`](../tools/coats/pelajes.py)).

Código: [`Caballo.cs`](../src/RideableHorse/Caballo.cs), [`Perra.cs`](../src/DogCompanion/Perra.cs).

## 2. Que la flecha caiga donde dice el punto

Dibujar una parábola es fácil. Lo difícil es que coincida con el tiro real, porque la animación del arco mueve la flecha hasta medio grado justo antes de que salga.

- La curva usa la **simulación de vuelo del propio juego**, desde el punto y la dirección reales de la flecha y no desde la cámara.
- Al soltar, el tiro sale por la dirección que la curva estaba mostrando.
- La vista se corre a un lado para que el arco no tape el blanco. Mover la cámara torcía la flecha más de 40 grados; se mueve justo antes de dibujar y se devuelve al terminar el cuadro.

| Arma | Distancia | Error medido |
|---|---|---|
| Arco artesanal | 18 a 180 m | 1 a 4 cm |
| Arco compuesto, tres tipos de flecha | 22 a 53 m | 1 a 6 cm |
| Tirachinas | 21 a 24 m | 1 a 9 cm |
| Arco artesanal, caminando | 32 m | 10 cm |

Código: [`CurvaTiro.cs`](../src/PreciseBowAim/CurvaTiro.cs).

## 3. Multijugador con pocos datos

Cada jugador maneja su caballo en su propio PC y manda solo el estado. Los demás lo dibujan con su propia copia del modelo.

```mermaid
sequenceDiagram
  participant A as Jugador A
  participant H as Anfitrión
  participant B as Jugador B
  B->>H: Saludo: tengo el mod
  A->>H: Estado (unos 50 bytes, 12 por segundo)
  H->>B: Reparte solo a quien saludó
  B->>B: Suaviza el movimiento, anima y suena
```

- Quieto, el caballo manda un paquete por segundo en vez de doce.
- Quien no tiene el mod no recibe nada y puede jugar igual.
- Los datos nuevos van al final del paquete, así una versión vieja y una nueva se entienden.
- El juego no les dice a los invitados la vida real de los enemigos. En Enemy Health Bars la manda el anfitrión.
- En Rescue Alert el anfitrión identifica a cada jugador por su conexión, no por lo que dice el paquete. Así nadie puede avisar en nombre de otro.

Código: [`RideableHorse/Red.cs`](../src/RideableHorse/Red.cs), [`EnemyHealthBars/Red.cs`](../src/EnemyHealthBars/Red.cs), [`RescueAlert/Red.cs`](../src/RescueAlert/Red.cs).

## 4. No bajar los FPS

La regla fue medir primero.

| Antes | Después |
|---|---|
| Buscar objetos en toda la escena: 74 ms | Preguntar solo por los cercanos en la capa correcta: 0,4 ms |
| Calcular los huesos siempre | Solo si el animal se ve en pantalla |
| Revisar el suelo en cada cuadro | 4 veces por segundo si está quieto |
| Repintar la textura de un camuflaje animado | Deslizar la capa de luz: cambian un par de números por cuadro |

Los camuflajes quietos no gastan nada por cuadro: el juego avisa cuando pone un arma en la mano y solo ahí se pinta.

Código: [`Movimiento.cs`](../src/WeaponSkins/Movimiento.cs), [`Traer.cs`](../src/DogCompanion/Traer.cs).

## 5. Probar sin otra persona conectada

Compilando con `-p:Prueba=si`, los mods reciben órdenes desde un archivo de texto mientras el juego corre: mover al jugador, crear un enemigo, cambiar de arma, tomar una foto o medir el costo por cuadro. La versión pública no lleva nada de eso.

Para la red hay un **jugador simulado**: lo que sale vuelve a entrar como si viniera de otra persona, con retraso y paquetes perdidos. Así aparecieron fallos que con una conexión perfecta no se ven. Rescue Alert se ensayó con siete a la vez, unos con el mod y otros sin él.

Código: [`RideableHorse/Tests.cs`](../src/RideableHorse/Tests.cs), [`DogCompanion/Tests.cs`](../src/DogCompanion/Tests.cs), [`RescueAlert/Tests.cs`](../src/RescueAlert/Tests.cs).

## Un fallo que vale la pena contar

Los camuflajes con luz se veían al apuntar, pero no con el arma en la cadera, y solo a veces.

La causa era la convivencia con otro mod, que dibuja las armas a partir de una lista de piezas que arma una sola vez. Si elegías el camuflaje con el arma ya en la mano, la capa de luz nacía después y quedaba por fuera de la lista. Se confirmó en la misma partida donde apareció: al guardar el arma y volver a sacarla, la luz volvía.

El arreglo le pide a ese mod que rehaga su lista solo cuando cambia una capa de luz. Sin ese mod instalado no hace nada.

Código: clase `VistaScopeWorks` en [`Skins.cs`](../src/WeaponSkins/Skins.cs).
