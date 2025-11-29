using UnityEngine;
using Unity.Netcode;
using System.Collections;
using System.Collections.Generic;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;

    public GameObject cartaPrefab;
    public Sprite[] spritesPeliculas;
    public Sprite[] spritesPersonajes;
    public Sprite spriteCartaBack;

    private int numParejas = 9;
    private float spacing = 4.25f;
    private Dictionary<ulong, CardController> firstSelectedCard = new Dictionary<ulong, CardController>();
    private Dictionary<ulong, CardController> secondSelectedCard = new Dictionary<ulong, CardController>();
    private Dictionary<ulong, int> puntosJugador = new Dictionary<ulong, int>();
    private Dictionary<ulong, bool> esperandoVerificacion = new Dictionary<ulong, bool>();

    private void Awake() {
        // configura el Singleton
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // solo el SERVER CREA las cartas
    public override void OnNetworkSpawn() {
        if (IsServer) SpawnCards();
    }

    // esta función devuelve el sprite correcto, según si es peli o personaje
    public Sprite GetSpriteForCard(int valor, int tipoId) {
        return tipoId == 0 ? spritesPeliculas[valor] : spritesPersonajes[valor];
    }

    // la función crea y ubica las cartas
    void SpawnCards() {
        // Lista (valor y tipo)
        List<(int valor, int tipoId)> cartas = new List<(int, int)>();
        
        // crea la pareja para cada valor
        for (int i = 0; i < numParejas; i++){
            cartas.Add((i, 0)); // pelicula
            cartas.Add((i, 1)); // personaje
        }

        // baraja la lista de cartas
        for (int i = cartas.Count - 1; i > 0; i--){
            int r = Random.Range(0, i + 1);
            var temp = cartas[i];
            cartas[i] = cartas[r];
            cartas[r] = temp;
        }

        // TABLERO
        int columnas = 6;
        int filas = 3;
        // centra las cartas en la pantalla
        float xOffset = -((columnas - 1) * spacing) / 2f;
        float yOffset = ((filas - 1) * spacing) / 2f;

        // crea cada carta en su casilla
        for (int i = 0; i < cartas.Count; i++){
            int x = i % columnas;
            int y = i / columnas;
            // ubica las cartas
            Vector3 pos = new Vector3(
                x * spacing + xOffset,
                yOffset - y * spacing,
                0
            );

            // instancia las cartas
            GameObject cartaGO = Instantiate(cartaPrefab, pos, Quaternion.identity);
            // las spawnea para que existan en la red
            var netObj = cartaGO.GetComponent<NetworkObject>();
            netObj.Spawn();

            // configura los valores de la carta
            var cc = cartaGO.GetComponent<CardController>();
            cc.valorCarta.Value = cartas[i].valor;
            cc.tipoCartaId.Value = cartas[i].tipoId;
            cc.spriteBack = spriteCartaBack;
        }
    }

    // la función controla la logica de selección de cartas por cada jugador
    public void NotificarCartaRevelada(CardController carta, ulong playerId) {
        // si el jugador aún no ha elegido su primera carta
        if (!firstSelectedCard.ContainsKey(playerId) || firstSelectedCard[playerId] == null){
            firstSelectedCard[playerId] = carta;    // guarda la info de la primera carta
        } 
        else if (!secondSelectedCard.ContainsKey(playerId) || secondSelectedCard[playerId] == null){    // si el jugador ya ha seleccionado la primera, ahora la segunda
            if (carta != firstSelectedCard[playerId]){  // evita seleccionar la misma carta 2 veces
                secondSelectedCard[playerId] = carta;   // guarda la info de la primera carta
                // comprueba si la pareja es la correcta
                esperandoVerificacion[playerId] = true;
                StartCoroutine(ComprobarPareja(playerId));  // llama a la corutina
            }
        }
    }

// esta funcion es una corutina que verifica si las dos cartas son pareja
    private IEnumerator ComprobarPareja(ulong playerId){
        yield return new WaitForSeconds(1.0f);  // espera 1 segundo para que el jugador pueda ver las cartas

        CardController first = firstSelectedCard.ContainsKey(playerId) ? firstSelectedCard[playerId] : null;
        CardController second = secondSelectedCard.ContainsKey(playerId) ? secondSelectedCard[playerId] : null;

        // si ambas cartas tienen el mismo valor, es una pareja corecta, entonces las elimina
        if (first.valorCarta.Value == second.valorCarta.Value){
            first.DesaparecerServerRpc();
            second.DesaparecerServerRpc();
            if (!puntosJugador.ContainsKey(playerId))   // suma puntos al jugador
                puntosJugador[playerId] = 0;
            puntosJugador[playerId]++;

            // actualiza la puntuación del jugador
            foreach (var obj in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (obj.ClientId == playerId)
                {
                    var playerObject = obj.PlayerObject;
                    var jugador = playerObject.GetComponent<JugadorController>();
                    if (jugador != null)
                    {
                        jugador.Puntos.Value = puntosJugador[playerId]; // el servidor escribe
                    }
                    break;
                }
            }
        } else{ // si es una pareja incorrecta, las tapa
            first.TaparServerRpc();
            second.TaparServerRpc();
        }
        
        // reset de la selección de cartas del jugador
        firstSelectedCard[playerId] = null;
        secondSelectedCard[playerId] = null;
        esperandoVerificacion[playerId] = false;
    }

    // esta función es para que el jugador no pueda destapar más de dos cartas a la vez
    public bool PuedeRevelarCarta(ulong playerId) {
        return !esperandoVerificacion.ContainsKey(playerId) || !esperandoVerificacion[playerId];
    }
}