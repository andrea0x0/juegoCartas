using UnityEngine;
using Unity.Netcode;
using UnityEngine.UIElements;
using TMPro;

public class JugadorController : NetworkBehaviour
{
    [SerializeField] 
    float velocidad = 5f;
    public Color[] coloresJugadores = {
        Color.red, Color.green, Color.blue, Color.yellow,
        new Color(1f, 0.3f, 1f), new Color(0.2f, 1f, 1f),
    };
    private TextMeshPro puntuacion;

    public NetworkVariable<int> Puntos = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // se llama cuando el objeto de red aparece en clientes/servidor
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // solo el propietario cambia su color
        if (IsOwner){
            int colorIndex = (int)OwnerClientId % coloresJugadores.Length;
            GetComponent<SpriteRenderer>().color = coloresJugadores[colorIndex];
        }

        Puntuacion();                         // crear el texto
        Puntos.OnValueChanged += OnPuntosChanged; // escuchar cambios de puntos
        ActualizarPuntos(Puntos.Value);       // inicializar texto con el valor actual (0)
    }

    // Update is called once per frame
    void Update(){
        if (!IsOwner) return;   // si no eres el propietario, no hace nada

        // movimiento del jugador
        Vector3 direccion = new Vector3(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical"),
            0
        );
        direccion.Normalize();
        transform.position += direccion * velocidad * Time.deltaTime;
    }

    void Puntuacion(){
        GameObject num = new GameObject("puntuacion");
        num.transform.SetParent(transform);

        // Centro exacto del jugador
        num.transform.localPosition = Vector3.zero;
        num.transform.localRotation = Quaternion.identity;
        // Escala pequeña para 2D
        num.transform.localScale = Vector3.one * 0.01f;

        puntuacion = num.AddComponent<TextMeshPro>();
        puntuacion.text = "0";

        // Apariencia del texto
        puntuacion.alignment = TextAlignmentOptions.Center;
        puntuacion.fontSize = 600;
        puntuacion.color = Color.black;
        puntuacion.textWrappingMode = TextWrappingModes.NoWrap;
        puntuacion.overflowMode = TextOverflowModes.Overflow;

        // Orden de dibujo por encima del círculo
        var sprite = GetComponent<SpriteRenderer>();
        var mr = puntuacion.GetComponent<MeshRenderer>();
        mr.sortingLayerID = sprite.sortingLayerID;
        mr.sortingOrder = sprite.sortingOrder + 1;
    }

    public void ActualizarPuntos(int nuevosPuntos){
        if (puntuacion == null) return;
        puntuacion.text = nuevosPuntos.ToString();
    }

    private void OnPuntosChanged(int oldValue, int newValue)
    {
        ActualizarPuntos(newValue);
    }

    void OnCollisionEnter2D(Collision2D collision){
        if (!IsOwner) return;

        // obtiene el componente CardController de la carta con la que colisionó y lo guarda 
        var carta = collision.gameObject.GetComponent<CardController>();
        if (carta != null){
            // llama a la función para saber qué carta es
            SolicitarRevelarCartaServerRpc(carta.NetworkObjectId);
        }
    }

    // la funcion se ejecuta en el server. Sirve para saber si la carta puede ser, o no, revelada
    [ServerRpc]
    void SolicitarRevelarCartaServerRpc(ulong cartaId){
        
        var cartaObj = NetworkManager.Singleton.SpawnManager.SpawnedObjects[cartaId];   // obtiene el objeto de la carta usando su ID
        var cartaComp = cartaObj.GetComponent<CardController>();    // consigue el componente CardController de la carta
        ulong playerId = OwnerClientId; // ID del jugador que solicitó revelar la carta

        // si la carta no está revelada, no ha desaparecido y si el jugador puede revelarla
        if (!cartaComp.isRevealed.Value && !cartaComp.isGone.Value && GameManager.Instance.PuedeRevelarCarta(playerId)){
            // llama a la funcion que está dentro del script CartaController para revelar la carta
            cartaComp.RevelarCartaParaJugador(playerId);
        }
    }
}
