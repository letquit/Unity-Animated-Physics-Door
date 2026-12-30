using UnityEngine;
using UnityEngine.InputSystem;

public class DoorTrigger : MonoBehaviour
{
    [SerializeField] private InputAction input;
    [SerializeField] private GameObject door;

    void Start ()
    {
        input.Enable();
        Application.targetFrameRate = 60;
    }

    void Update ()
    {
        if(input.WasPressedThisFrame())
        {
            if(door.TryGetComponent<IInteractable>(out var interactable))
            {
                interactable.Interact(null);
            }
        }
    }
}
