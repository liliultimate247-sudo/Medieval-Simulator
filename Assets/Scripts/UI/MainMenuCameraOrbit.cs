using UnityEngine;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Gently sways the Main Menu camera around a focal point for a living 3D title screen.
    /// </summary>
    public class MainMenuCameraOrbit : MonoBehaviour
    {
        [SerializeField] private Vector3 lookAtTarget = new Vector3(1.2f, 1.4f, 0f);
        [SerializeField] private float swayAngle = 5f;
        [SerializeField] private float swaySpeed = 0.25f;

        private Vector3 _baseOffset;

        private void Start()
        {
            _baseOffset = transform.position - lookAtTarget;
        }

        private void LateUpdate()
        {
            float angle = Mathf.Sin(Time.time * swaySpeed) * swayAngle;
            Vector3 rotatedOffset = Quaternion.Euler(0f, angle, 0f) * _baseOffset;
            transform.position = lookAtTarget + rotatedOffset;
            transform.LookAt(lookAtTarget);
        }
    }
}
