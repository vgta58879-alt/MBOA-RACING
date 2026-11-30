using UnityEngine;

public class WheelVisualSync : MonoBehaviour
{
    [System.Serializable]
    private struct WheelPair
    {
        public WheelCollider wheelCollider;
        public Transform visual;
    }

    [SerializeField] private WheelPair[] wheels = new WheelPair[4];

    private void LateUpdate()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            WheelPair pair = wheels[i];

            if (pair.wheelCollider == null || pair.visual == null)
                continue;

            pair.wheelCollider.GetWorldPose(
                out Vector3 position,
                out Quaternion rotation
            );

            pair.visual.SetPositionAndRotation(position, rotation);
        }
    }
}
