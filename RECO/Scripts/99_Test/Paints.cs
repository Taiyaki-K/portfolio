using RECO.Core;
using UnityEngine;

namespace RECO.HOGE
{
    public class Paints : MonoBehaviour, IInteractable
    {
        public void Interact(Vector2 _)
        {

            Debug.Log("You painted the wall!");
        }
    }
}
