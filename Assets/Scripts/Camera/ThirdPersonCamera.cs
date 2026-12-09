using UnityEngine;

namespace WildBond.Camera
{
    /// <summary>
    /// Third-person follow camera. Drag on the right half of the screen (touch) or with the
    /// mouse (editor) to orbit; the player moves relative to this camera's yaw.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 6.5f;
        public float minPitch = -8f;
        public float maxPitch = 48f;

        private float yaw;
        private float pitch = 16f;
        private bool snapped;

        private void Update()
        {
            // Touch orbit: drag anywhere on the right 60% of the screen.
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Moved && touch.position.x > Screen.width * 0.4f)
                {
                    yaw += touch.deltaPosition.x * 0.25f;
                    pitch -= touch.deltaPosition.y * 0.25f;
                }
            }

            // Mouse orbit is for editor/desktop testing only. On phones a touch also
            // reports as a mouse button (Input.simulateMouseWithTouches is on by
            // default), so without this guard one drag would orbit twice: once from
            // the touch branch above and once here, roughly 10x too fast.
            if (Input.touchCount == 0 && Input.GetMouseButton(0) &&
                Input.mousePosition.x > Screen.width * 0.4f)
            {
                yaw += Input.GetAxis("Mouse X") * 2.4f;
                pitch -= Input.GetAxis("Mouse Y") * 2.4f;
            }

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 anchor = target.position + Vector3.up * 1.7f;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desired = anchor + rotation * new Vector3(0f, 0f, -distance);
            if (desired.y < 0.6f) desired.y = 0.6f;

            if (!snapped)
            {
                transform.position = desired;
                snapped = true;
            }
            else
            {
                float t = 1f - Mathf.Exp(-14f * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, desired, t);
            }
            transform.LookAt(anchor);
        }
    }
}
