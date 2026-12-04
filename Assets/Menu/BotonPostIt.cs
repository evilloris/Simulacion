
using UnityEngine;
using UnityEngine.EventSystems;

public class BotonPostIt : MonoBehaviour, IPointerEnterHandler
{
    public MenuBoardController menu;

    [Range(0, 2)]
    public int indiceBoton;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (menu != null)
            menu.SeleccionarConMouse(indiceBoton);
    }
}
