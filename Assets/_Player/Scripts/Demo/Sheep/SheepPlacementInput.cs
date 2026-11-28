using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;



// Set the aim later in the frame to give my camera a fighting chance. 
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInput), typeof(PlayerSheepPlacement))]



public sealed class SheepPlacementInput : MonoBehaviour
{
    // OPTIONAL! This is only needed for the DEMO keyboard shortcut.
   // [SerializeField] private DemoSpecialSheepInventory demoInventory;

    private PlayerSheepPlacement placement;
    private InputAction aim;
    private InputAction confirm;
    private InputAction callDemoSheep;



    private void Start()
    {
        placement = GetComponent<PlayerSheepPlacement>();

        //Resolve the actions from players Input Action asset once
        InputActionAsset actions = GetComponent<PlayerInput>().actions;
        aim = actions?.FindAction("Player/SheepAim");
        confirm = actions?.FindAction("Player/SheepConfirm");
        callDemoSheep = actions?.FindAction("Player/CallDemoSheep");

        if (aim == null || confirm == null)
        {
            Debug.LogError("Add SheepAim and SheepConfirm to the Player action map, you dum dum", this);
            enabled = false;
        }
    }



    private void LateUpdate()
    {
        // Hide aiming during pause or while another action map has control.
        if (Time.timeScale <= 0f || !aim.enabled || !confirm.enabled)
        {
            placement.HidePreview();
            return;
        }

        //if (demoInventory != null && Pressed(callDemoSheep))
         //   demoInventory.TryCall();

        // Give inventory UI clock to the UI whist cursor is ovr it.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            placement.HidePreview();
            return;
        }

        // The mechanic decides what the click means based on carry slot
        placement.UpdateAim(aim.ReadValue<Vector2>(), Pressed(confirm));
    }



    private void OnDisable()
    {
        if (placement != null)
            placement.HidePreview();
    }



    /// <summary>Checks for a new input press this frame.</summary>
    /// <param name="action">The input action to check.</param>
    /// <returns>True if the enabled action was just pressed.</returns>
    private static bool Pressed(InputAction action)
    {
        // A new press counts one, holding the button doesnt do shit
        return action != null && action.enabled && action.WasPressedThisFrame();
    }
}
