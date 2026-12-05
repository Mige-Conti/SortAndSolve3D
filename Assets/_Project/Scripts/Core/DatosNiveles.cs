using UnityEngine;

// Datos de los 3 niveles. Los mapas se leen como una cuadrícula (fila 0 = norte):
//  #  muro      .  piso      @  Jack      T  tableta de Leydi
//  a n r m v y b  = CAJAS de residuo (azul, negro, rojo, marrón, verde, amarillo, blanco)
//  A N R M V Y B  = TACHOS de ese color
//  o  piedra     ~  bache    *  ácido    D  puerta    _  placa de presión
//  1 2  = extremos de la patrulla de la primera rata     3 4 = segunda rata
// Todos los niveles fueron verificados con un solucionador que usa las mismas reglas del juego.
public class DatosNivel
{
    public int numero;
    public string nombre;
    public string subtitulo;
    public string dificultad;
    public int movimientos;
    public int vidas = 3;
    public string[] mapa;
    public string[] dialogo; // formato "expresion|texto"
}

public static class DatosNiveles
{
    public static readonly string[] Etiquetas = { "PAPEL Y CARTÓN", "NO APROVECHABLE", "PELIGROSO", "ORGÁNICO", "VIDRIO", "METAL", "PLÁSTICO" };

    public static DatosNivel Obtener(int n)
    {
        n = Mathf.Clamp(n, 1, 3);
        return Lista[n - 1];
    }

    public static readonly DatosNivel[] Lista = new DatosNivel[]
    {
        new DatosNivel
        {
            numero = 1,
            nombre = "Callejón Arcoíris",
            subtitulo = "5 tachos, 6 cajas, un bache y ácido",
            dificultad = "DIFÍCIL",
            movimientos = 125,
            mapa = new string[]
            {
            "###########",
            "#A.N.R.Y.V#",
            "#.........#",
            "#a..n..y..#",
            "#.~..#..*.#",
            "#....o....#",
            "#...r...v.#",
            "#.y.......#",
            "#.........#",
            "#....T....#",
            "#....@....#",
            "###########"
            },
            dialogo = new string[]
            {
                "saludando|Enlace de audio estabilizado. Buenos días, Jack. Soy Leydi, tu supervisora. Hoy el sector necesita una limpieza muy seria.",
                "intelectual|Reglas de oro, paso 1: Jack camina UNA casilla por tecla. Usa W A S D o las flechas. Ojo: cada paso gasta un movimiento y la barra de arriba se vacía.",
                "seria|Paso 2: para empujar una caja solo camina contra ella. Empujas UNA a la vez, y solo si detrás no hay un muro ni otra caja. Si la dejas contra una pared, ya no la podrás sacar.",
                "intelectual|Paso 3: cada color de tacho recibe un tipo de residuo, según la norma NTP 900.058. Azul: papel y cartón. Negro: no aprovechable. Rojo: peligroso. Amarillo: metales. Verde: vidrio.",
                "seria|Paso 4: la caja lleva una etiqueta y una luz del color de su tacho. Empújala hasta el tacho correcto y será absorbida. Si te equivocas de tacho, Jack pierde una vida.",
                "bromista|Paso 5: el ÁCIDO verde disuelve las cajas y quema a Jack. El BACHE se traga las cajas. Pero tiene truco: una PIEDRA gris rellena el bache y el camino queda seguro. La piedra nunca entra a un tacho.",
                "intelectual|Paso 6: piensa antes de empujar. Una caja pegada a una esquina es una caja perdida. Casi todas las cajas se llevan al tacho en línea recta, así que busca su columna o su fila.",
                "seria|Paso 7: atajos. R reinicia el nivel, P o ESC pausan, H muestra u oculta la ruta de flechas, y E me vuelve a consultar. Tienes tres vidas.",
                "saludando|Este nivel es difícil, pero tú puedes. Sigue la ruta que te voy a marcar. ¡Vamos, Jack!"
            }
        },
        new DatosNivel
        {
            numero = 2,
            nombre = "Almacén Tóxico",
            subtitulo = "Puerta con placa, rata y 5 tachos",
            dificultad = "MUY DIFÍCIL",
            movimientos = 230,
            mapa = new string[]
            {
            "###########",
            "#.V.B.A.N.#",
            "#M.~......#",
            "##........#",
            "##.o..*...#",
            "##........#",
            "#####D#####",
            "#._.......#",
            "#..m.v.a..#",
            "#....b.n..#",
            "#.o.......#",
            "#...T.1...#",
            "#...@.2...#",
            "###########"
            },
            dialogo = new string[]
            {
                "seria|Jack, bienvenido al Almacén Tóxico. Aquí las cosas se ponen serias y los tachos están al otro lado de una puerta blindada.",
                "intelectual|Paso 1: la puerta solo se abre mientras haya algo pesado sobre la PLACA de presión. Una piedra sirve perfecto, porque la puedes dejar encima todo el tiempo.",
                "seria|Paso 2: lleva la piedra a la placa y luego empuja las cajas por la puerta, una por una, siempre por la misma columna. Si sacas la piedra de la placa, la puerta se cierra.",
                "intelectual|Paso 3: al otro lado hay tres colores nuevos para ti. Marrón: residuos orgánicos. Blanco: plásticos. Verde: vidrio. Fíjate en la etiqueta de cada caja antes de empujarla.",
                "bromista|Paso 4: hay un bache que bloquea el tacho marrón. Necesitarás una segunda piedra para rellenarlo antes de entregar ese residuo.",
                "seria|Paso 5: cuidado con la RATA. Patrulla cerca de donde empiezas, y si te toca pierdes una vida. Mantén una casilla de distancia de su recorrido.",
                "intelectual|Paso 6: no empujes una caja hasta quedarte sin salida. Si la caja cierra el único pasillo, tú también te quedas encerrado. Planifica el orden de las cajas.",
                "saludando|Te marco la ruta. Respira hondo y confía en el plan, Jack."
            }
        },
        new DatosNivel
        {
            numero = 3,
            nombre = "Laboratorio del Caos",
            subtitulo = "Los 7 tachos juntos, puerta, 2 baches y ácido",
            dificultad = "EXTREMO",
            movimientos = 350,
            mapa = new string[]
            {
            "###########",
            "#A.N.R.Y.V#",
            "#.........#",
            "#M.......B#",
            "#..~...~..#",
            "#...o.*...#",
            "#.........#",
            "#####D#####",
            "#.._......#",
            "#....n.r..#",
            "#...myo...#",
            "#.b..a.v..#",
            "#........1#",
            "#..T......#",
            "#..@.....2#",
            "###########"
            },
            dialogo = new string[]
            {
                "seria|Jack, este es el último sector y el más difícil. Aquí están los SIETE tachos de la norma NTP 900.058 y un cargamento de cajas de todos los colores.",
                "intelectual|Repaso rápido. Azul papel, negro no aprovechable, rojo peligroso, amarillo metal, verde vidrio, marrón orgánico y blanco plástico. La leyenda de colores está a la izquierda de tu pantalla.",
                "seria|Paso 1: abajo hay una placa y una piedra. Pon la piedra sobre la placa para abrir la puerta. Es la única forma de pasar las cajas al laboratorio.",
                "intelectual|Paso 2: arriba hay baches y ácido en medio del camino. Usa la segunda piedra para tapar un bache y planifica las rutas de las cajas para no rozar el ácido.",
                "bromista|Paso 3: los tachos marrón y blanco están en las paredes laterales, así que las cajas llegan empujándolas de lado. Los otros cinco reciben las cajas desde abajo.",
                "seria|Paso 4: una rata corre por la esquina inferior derecha. Quédate lejos de su recorrido. Tienes tres vidas y los movimientos son justos.",
                "saludando|Si lo logras, el barrio entero respira mejor. Yo creo en ti, Jack. ¡Adelante!"
            }
        }
    };
}
