using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class GestionConectar : MonoBehaviour
{

    public void conectarComoHost(){
        NetworkManager.Singleton.StartHost();
    }
    
    public void conectarComoCliente(){
        NetworkManager.Singleton.StartClient();
    }
    
    public void desconectar(){
        NetworkManager.Singleton.Shutdown();

    }
}
