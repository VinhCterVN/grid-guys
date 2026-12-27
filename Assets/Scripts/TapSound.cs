using UnityEngine;
using UnityEngine.EventSystems;

// Plays a tap when a button is clicked.
public class TapSound : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData eventData) => Sounds.Play(Sound.Tap);
}
