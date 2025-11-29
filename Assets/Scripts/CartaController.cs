using UnityEngine;
using Unity.Netcode;

public class CardController : NetworkBehaviour
{
    public NetworkVariable<int> valorCarta = new NetworkVariable<int>();   
    public NetworkVariable<int> tipoCartaId = new NetworkVariable<int>(); // 0 = pelicula, 1 = personaje
    public Sprite spriteBack;
    private SpriteRenderer sr;
    private BoxCollider2D boxCollider;
    public NetworkVariable<bool> isRevealed = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> isGone = new NetworkVariable<bool>(false);

    private void Awake(){
        // obtiene los componentes del GameObject de la carta
        sr = GetComponent<SpriteRenderer>();
        boxCollider = GetComponent<BoxCollider2D>();
    }

    // la funcion revela la carta
    public void RevelarCartaParaJugador(ulong playerId){
        isRevealed.Value = true;
        GameManager.Instance.NotificarCartaRevelada(this, playerId);    // avisa al GameManager que etsa carta fue revelada por un jugador
    }

    // Update is called once per frame
    private void Update() {
        // si la carta está eliminada, la desactiva
        if (isGone.Value){
            gameObject.SetActive(false);
            return;
        }

        // actualiza el sprite segun si está revelada o no
        // si la carta está revelada, entonces pon el sprite de la carta frontal, sino pon el sprite trasero
        sr.sprite = isRevealed.Value
            ? GameManager.Instance.GetSpriteForCard(valorCarta.Value, tipoCartaId.Value)
            : spriteBack;
    }

    [ServerRpc] // solo el SERVER puede EJECUTAR la función
    public void TaparServerRpc(){   // la función tapa las cartas
        isRevealed.Value = false;   // pone el sprite de la parte trasera
        sr.sprite = spriteBack; // vuelve a no estar revelada
    }

    [ServerRpc]
    public void DesaparecerServerRpc(){ //la función marca la carta como eliminada
        isGone.Value = true;
    }
}
