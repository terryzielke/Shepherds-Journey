using System.Net.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;



[DisallowMultipleComponent]




public sealed class DemoCameraControls: MonoBehaviour
{
    [SerializeField] private PlayerCameraDirector director;
    [SerializeField] private PuzzleCameraRoom puzzleRoom;
    [SerializeField] private Transform wallView;
    [SerializeField] private DemoCameraArena arena;
    [SerializeField] private Transform newSheepFocus;


    private bool puzzleOpen;
    private bool wallRequested;
    private bool testingCombat;
    private bool volleyActive;



    private void Update()
    {
        Keyboard keys = Keyboard.current;

        if (director == null
            || keys == null
            || !Application.isFocused)
            return;

        // Room flow will replace F5. This provides the first view.
        if (keys.f5Key.wasPressedThisFrame && puzzleRoom != null)
        {
            if(puzzleOpen)
            {
                director.ExitPuzzle(puzzleRoom);
                puzzleOpen = false;
                wallRequested = false;
            }

            else
            {
                puzzleOpen = director.EnterPuzzle(puzzleRoom);
            }
        }

        // Jon's approache/exit tiggers will replace F6
        if (keys.f6Key.wasPressedThisFrame && puzzleOpen && wallView != null && !testingCombat)
        {
            wallRequested = !wallRequested;
            director.SetWallView(puzzleRoom, wallRequested ? wallView : null);
        }

        // combat publishes the start, actor bounds, and end of its encounter.
        if (keys.f7Key.wasPressedThisFrame)
            ShowCombat(3);

        else if (keys.f8Key.wasPressedThisFrame)
            ShowCombat(10);

        if (testingCombat && arena != null)
            UpdateArena(keys);

        // Herd sytem replaces these keys with its confirmed recruitment event. For the demo
        // the focus marker should be on a visable model by the player. 
        if (keys.f11Key.wasPressedThisFrame)
            director.TryPlayRecruitment(newSheepFocus, false);

        if (keys.f12Key.wasPressedThisFrame)
            director.TryPlayRecruitment(newSheepFocus, true);
    }



    private void ShowCombat(int count)
    {
        if (arena == null)
            return;

        arena.ShowFormation(count);
        testingCombat = director.EnterCombat(arena.transform, arena.GetFramingBounds());

        if (!testingCombat)
        {
            arena.HideFormation();
            return;
        }

        volleyActive = false;
        director.SetCombatVolleyActive(arena.transform, false);
    }



    private void UpdateArena(Keyboard keys)
    {
        if(keys.backspaceKey.wasPressedThisFrame)
        {
            director.ExitCombat(arena.transform);
            arena.HideFormation();
            testingCombat = false;
            return;
        }

        // V simulates a bark. You can remove a sheep while V is locked on and see the new framing.
        if (keys.vKey.wasPressedThisFrame && (volleyActive || director.IsCombatReframeSettled))
        {
            volleyActive = !volleyActive;
            director.SetCombatVolleyActive(arena.transform, volleyActive);
        }

        if (keys.f9Key.wasPressedThisFrame && arena.RemoveSheep(true))
            director.SetCombatBounds(arena.transform, arena.GetFramingBounds());

        if (keys.f10Key.wasPressedThisFrame && arena.RemoveSheep(false))
            director.SetCombatBounds(arena.transform, arena.GetFramingBounds());

        if (director.IsCombatViewReady)
        {
            // This moves only the demo token, never the real player controller.
            float up = keys.upArrowKey.isPressed ? 1f : 0f;
            float down = keys.downArrowKey.isPressed ? 1f : 0f;
            arena.MoveGuard(up - down, Time.deltaTime);
        }

    }
}
