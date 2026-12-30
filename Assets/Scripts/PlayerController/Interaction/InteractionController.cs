using UnityEngine;
using UnityEngine.InputSystem;

public class InteractionController : MonoBehaviour
{
    [SerializeField] private float range = 1.5f;
    
    void TryInteract ()
    {
        Transform cam = Camera.main.transform;
        Ray ray = new Ray(cam.position, cam.forward);

        if(!Physics.Raycast(ray, out RaycastHit hit, range))
            return;
        
        if(!hit.collider.TryGetComponent<IInteractable>(out IInteractable interactable))
            return;

        interactable.Interact(new InteractionData
        {
            Origin = cam.position,
            Direction = cam.forward
        });
    }

    public void OnInteractInput (InputAction.CallbackContext ctx)
    {
        if(ctx.phase == InputActionPhase.Started)
        {
            TryInteract();
        }
    }
}
