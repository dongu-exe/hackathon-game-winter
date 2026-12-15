using UnityEngine;

namespace CircusKosmos
{
    [RequireComponent(typeof(CircusCatcherController))]
    public class CircusInputHandler : MonoBehaviour
    {
        private CircusCatcherController catcher;

        private void Awake()
        {
            catcher = GetComponent<CircusCatcherController>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Keypad7))
                catcher.SelectTopLeft();
            else if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Keypad1))
                catcher.SelectBottomLeft();
            else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Keypad9))
                catcher.SelectTopRight();
            else if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.Keypad3))
                catcher.SelectBottomRight();

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                catcher.MoveLeft();
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                catcher.MoveRight();

            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                catcher.AimUp();
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                catcher.AimDown();
        }
    }
}