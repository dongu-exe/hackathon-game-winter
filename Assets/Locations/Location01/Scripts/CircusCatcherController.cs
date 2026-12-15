using System;
using UnityEngine;

namespace CircusKosmos
{
    public class CircusCatcherController : MonoBehaviour
    {
        [Header("Визуал циркача")]
        [SerializeField] private GameObject topLeftPose;
        [SerializeField] private GameObject bottomLeftPose;
        [SerializeField] private GameObject topRightPose;
        [SerializeField] private GameObject bottomRightPose;

        [Header("Позиция циркача на арене")]
        [SerializeField] private RectTransform characterRoot;
        [SerializeField] private float leftAnchorX = -120f;
        [SerializeField] private float rightAnchorX = 120f;

        public CircusPosition CurrentPosition { get; private set; } = CircusPosition.BottomLeft;
        public event Action<CircusPosition> OnPositionChanged;

        private bool isTop = false;
        private bool isRight = false;

        private void Start()
        {
            UpdateState();
        }

        public void MoveLeft()
        {
            isRight = false;
            UpdateState();
        }

        public void MoveRight()
        {
            isRight = true;
            UpdateState();
        }

        public void AimUp()
        {
            isTop = true;
            UpdateState();
        }

        public void AimDown()
        {
            isTop = false;
            UpdateState();
        }

        public void SetPosition(CircusPosition newPosition)
        {
            isTop = newPosition == CircusPosition.TopLeft || newPosition == CircusPosition.TopRight;
            isRight = newPosition == CircusPosition.TopRight || newPosition == CircusPosition.BottomRight;
            UpdateState();
        }

        public void SelectTopLeft() => SetPosition(CircusPosition.TopLeft);
        public void SelectBottomLeft() => SetPosition(CircusPosition.BottomLeft);
        public void SelectTopRight() => SetPosition(CircusPosition.TopRight);
        public void SelectBottomRight() => SetPosition(CircusPosition.BottomRight);

        private void UpdateState()
        {
            if (!isRight && isTop) CurrentPosition = CircusPosition.TopLeft;
            else if (!isRight && !isTop) CurrentPosition = CircusPosition.BottomLeft;
            else if (isRight && isTop) CurrentPosition = CircusPosition.TopRight;
            else CurrentPosition = CircusPosition.BottomRight;

            if (characterRoot != null)
            {
                Vector2 pos = characterRoot.anchoredPosition;
                pos.x = isRight ? rightAnchorX : leftAnchorX;
                characterRoot.anchoredPosition = pos;
            }

            if (topLeftPose != null) topLeftPose.SetActive(CurrentPosition == CircusPosition.TopLeft);
            if (bottomLeftPose != null) bottomLeftPose.SetActive(CurrentPosition == CircusPosition.BottomLeft);
            if (topRightPose != null) topRightPose.SetActive(CurrentPosition == CircusPosition.TopRight);
            if (bottomRightPose != null) bottomRightPose.SetActive(CurrentPosition == CircusPosition.BottomRight);

            OnPositionChanged?.Invoke(CurrentPosition);
        }
    }
}