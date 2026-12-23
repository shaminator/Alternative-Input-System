using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // Works with either route: drag in an input from the Hierarchy,
    // or leave it empty and pick a channel from the profile.
    [AddComponentMenu("Alt Input/Examples/Paddle")]
    public class PaddleExample : MonoBehaviour
    {
        [SerializeField] private ChannelReference controller = new ChannelReference();
        [SerializeField] private float minY = -2.6f;
        [SerializeField] private float maxY = 2.33f;

        private Channel _channel;

        void OnEnable()
        {
            _channel = controller.Channel;
            if (_channel == null)
            {
                Debug.LogWarning($"{name}: no input or channel set on the Paddle.", this);
                return;
            }
            _channel.onValueChanged.AddListener(Move);
        }

        void OnDisable()
        {
            _channel?.onValueChanged.RemoveListener(Move);
            _channel = null;
        }

        void Move(float value)
        {
            float y = Mathf.Lerp(minY, maxY, value);
            transform.position = new Vector3(transform.position.x, y, transform.position.z);
        }

        // Polling works too, with no listeners at all:
        // void Update()
        // {
        //     if (SerialControl.Binary("fire")?.WasPressedThisFrame == true) Debug.Log("Fire!");
        // }
    }
}
