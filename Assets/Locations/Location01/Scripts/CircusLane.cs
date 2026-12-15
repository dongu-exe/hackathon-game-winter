using System;
using UnityEngine;

namespace CircusKosmos
{
    public class CircusLane : MonoBehaviour
    {
        [Header("Настройка лотка")]
        [SerializeField] private CircusPosition lanePosition;
        [Tooltip("Спрайты/сегменты кегли на лотке от верха до края ловли (обычно 4-5 шагов)")]
        [SerializeField] private GameObject[] stepSegments;

        public CircusPosition LanePosition => lanePosition;
        public event Action<CircusPosition> OnPinReachedEnd;

        private bool[] activeSteps;

        private void Awake()
        {
            activeSteps = new bool[stepSegments.Length];
            ClearLane();
        }

        public void ClearLane()
        {
            if (activeSteps == null) return;

            for (int i = 0; i < activeSteps.Length; i++)
            {
                activeSteps[i] = false;
                if (stepSegments[i] != null)
                    stepSegments[i].SetActive(false);
            }
        }

        public void SpawnPin()
        {
            if (activeSteps == null || activeSteps.Length == 0) return;

            activeSteps[0] = true;
            RefreshVisuals();
        }

        public void AdvanceStep()
        {
            if (activeSteps == null || activeSteps.Length == 0) return;

            int lastIndex = activeSteps.Length - 1;
            bool reachedEnd = activeSteps[lastIndex];

            for (int i = lastIndex; i > 0; i--)
            {
                activeSteps[i] = activeSteps[i - 1];
            }
            activeSteps[0] = false;

            RefreshVisuals();

            if (reachedEnd)
            {
                OnPinReachedEnd?.Invoke(lanePosition);
            }
        }

        private void RefreshVisuals()
        {
            for (int i = 0; i < stepSegments.Length; i++)
            {
                if (stepSegments[i] != null)
                    stepSegments[i].SetActive(activeSteps[i]);
            }
        }
    }
}