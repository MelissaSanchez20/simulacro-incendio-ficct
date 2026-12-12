using UnityEngine;

// Extintor apoyado en el edificio. El jugador lo recoge con E (InteraccionJugador):
// este objeto desaparece y el jugador pasa a tener el extintor en la mano (Extintor).
public class ExtintorRecogible : MonoBehaviour
{
    [SerializeField] string mensajeInteraccion = "Pulsa E para recoger el extintor";

    public string MensajeInteraccion => mensajeInteraccion;
    public bool Disponible => gameObject.activeInHierarchy;

    public void Recoger(Extintor extintor)
    {
        if (extintor == null || !Disponible)
        {
            return;
        }
        extintor.Equipar();
        gameObject.SetActive(false);
    }
}
