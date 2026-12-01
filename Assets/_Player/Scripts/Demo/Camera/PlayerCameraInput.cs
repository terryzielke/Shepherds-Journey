using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.InputSystem;



[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInput))]



public sealed class PlayerCameraInput : MonoBehaviour
{
    [SerializeField] private PlayerCameraDirector director;


    private InputAction look;
    private InputAction move;
    private InputAction angleLock;
    private InputAction inspect;



    private void Start()
    {
        // Reads the asseet owned by this Player input... as the input manages maps and devices 
        // for each player.
        PlayerInput input = GetComponent<PlayerInput>();
        InputActionAsset actions = input.actions;

        look = actions?.FindAction("Player/CameraLook");
        move = actions?.FindAction("Player/Move");
        angleLock = actions?.FindAction("Player/CameraToggleLock");
        inspect = actions?.FindAction("Player/CameraAimCursor");

        if (director == null
            || look == null
            || move == null
            || angleLock == null
            || inspect == null)
        {
            Debug.LogError("Assign the cCam.D, add CameraLook, CameraToggleLock, CameraAimCursor", this);
            enabled = false;
        }
    }



    private void Update()
    {
        if (!Application.isFocused)
        {
            ResetDirectorInput();
            return;
        }

        // Cameralock is just fucking with the moust behind the scenes. Move is only 
        // observed here so auto cam pans keep a held movement direction stable.
        director.SetInput(ReadVector(look), ReadVector(move),
            angleLock.enabled && angleLock.WasPressedThisFrame(),
            inspect.enabled && inspect.IsPressed());
    }



    private void OnDisable()
    {
        // No stale inspect hold or mouse delta should live to see another input switch
        ResetDirectorInput();
    }


    private void ResetDirectorInput()
    {
        if (director != null)
            director.SetInput(Vector2.zero, Vector2.zero, false, false);
    }



    private static Vector2 ReadVector(InputAction action)
    {
        return action.enabled ? action.ReadValue<Vector2>() : Vector2.zero;
    }
}
