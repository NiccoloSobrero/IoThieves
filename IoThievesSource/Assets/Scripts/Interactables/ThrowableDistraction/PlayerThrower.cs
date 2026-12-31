using Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Interactables.ThrowableDistraction
{
    public class PlayerThrower : MonoBehaviour
    {
        private static readonly int IsThrowing = Animator.StringToHash("IsThrowing");

        [Header("References")] 
        [SerializeField] private Camera cam;
        [SerializeField] private Transform holdPoint;
        [SerializeField] private Animator characterAnimator;

        [Header("Throw Settings")]
        [SerializeField] private float minPower = 3f;
        [SerializeField] private float maxPower = 15f;
        [SerializeField] private float powerStep = 1f;
        [SerializeField] private float verticalBoost = 4f;

        private Throwable _heldThrowable;
        private float _currentPower;
        private Vector3 _aimDirection;
        
        private Plane _ground;
        
        [Header("Trajectory preview")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private int steps = 25;
        [SerializeField] private float timeStep = 0.1f;

        [SerializeField] private GameObject impactPointObj;

        private LayerMask _throwableCollisionMask;

        public bool IsHolding => _heldThrowable != null;

        private void Awake()
        {
            if (!cam) cam = Camera.main;
            _currentPower = (minPower + maxPower) * 0.5f;

            _ground = new Plane(Vector3.up, Vector3.zero);
            
            lineRenderer.positionCount = 0;
        }

        private void OnEnable()
        {
            EventsManager.OnThrow.AddListener(Throw);
            EventsManager.OnIncreaseThrowDistance.AddListener(IncreaseThrowDistance);
            EventsManager.OnDecreaseThrowDistance.AddListener(DecreaseThrowDistance);
        }

        private void OnDisable()
        {
            EventsManager.OnThrow.RemoveListener(Throw);
            EventsManager.OnIncreaseThrowDistance.RemoveListener(IncreaseThrowDistance);
            EventsManager.OnDecreaseThrowDistance.RemoveListener(DecreaseThrowDistance);
        }

        private void Update()
        {
            if (!IsHolding)
            {
                HideTrajectory();
                return;
            }

            UpdateAimDirection();
            Vector3 initialVelocity = ComputeInitialVelocity();

            ShowTrajectory(holdPoint.position, initialVelocity);
        }
        
        public bool TryPickUp(Throwable target, float attractionRange)
        {
            if (IsHolding || target == null) return false;

            _heldThrowable = target;
            _heldThrowable.Init(holdPoint, attractionRange);
            
            SetCollisionMask();

            return true;
        }

        public bool TrySpawnAndPickUp(GameObject throwablePrefab, Vector3 spawnPosition, float attractionRange)
        {
            if (IsHolding || throwablePrefab == null) return false;

            GameObject spawned = Instantiate(throwablePrefab, spawnPosition, Quaternion.identity);

            if (TryPickUp(spawned.GetComponent<Throwable>(), attractionRange)) return true;

            Destroy(spawned);
            return false;
        }

        public void Throw()
        {
            if (!IsHolding) return;

            Vector3 initialVelocity = ComputeInitialVelocity();

            _heldThrowable.OnThrown();
            _heldThrowable.Rb.linearVelocity = initialVelocity;
            
            characterAnimator.SetTrigger(IsThrowing);

            _heldThrowable = null;
            HideTrajectory();
        }

        public void IncreaseThrowDistance()
        {
            if (!IsHolding) return;
            
            _currentPower = Mathf.Clamp(_currentPower + powerStep, minPower, maxPower);
        }

        public void DecreaseThrowDistance()
        {
            if (!IsHolding) return;
            
            _currentPower = Mathf.Clamp(_currentPower - powerStep, minPower, maxPower);
        }

        private void UpdateAimDirection()
        {
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (_ground.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 dir = hitPoint - holdPoint.position;
                dir.y = 0f;
                
                if (dir.sqrMagnitude > 0.01f)
                {
                    _aimDirection = dir.normalized;
                }
            }
            else
            {
                _aimDirection = transform.forward;
                _aimDirection.y = 0f;
                _aimDirection.Normalize();
            }
        }

        private Vector3 ComputeInitialVelocity()
        {
            Vector3 horizontal = _aimDirection * _currentPower;
            Vector3 vertical = Vector3.up * verticalBoost;
            return horizontal + vertical;
        }

        private void SetCollisionMask()
        {
            int layer = _heldThrowable.gameObject.layer;
            _throwableCollisionMask = 0;

            for (int i = 0; i < 32; i++)
            {
                if (!Physics.GetIgnoreLayerCollision(layer, i))
                {
                    _throwableCollisionMask |= 1 << i;
                }
            }
        }

        private void ShowTrajectory(Vector3 startPos, Vector3 initialVelocity)
        {
            lineRenderer.positionCount = steps;
            lineRenderer.SetPosition(0, startPos);

            Vector3 lastPos = startPos;

            for (int i = 1; i < steps; i++)
            {
                // Same arc the physics engine will integrate, whatever the preview's own step is
                float t = i * timeStep;
                Vector3 pos = startPos + initialVelocity * t + 0.5f * t * (t + Time.fixedDeltaTime) * Physics.gravity;

                if (Physics.Linecast(lastPos, pos, out RaycastHit hit, _throwableCollisionMask, QueryTriggerInteraction.Ignore))
                {
                    lineRenderer.SetPosition(i, hit.point);
                    lineRenderer.positionCount = i + 1;

                    impactPointObj.transform.position = hit.point;
                    impactPointObj.SetActive(true);

                    return;
                }

                lineRenderer.SetPosition(i, pos);
                lastPos = pos;
            }
            
            impactPointObj.SetActive(false);
        }

        private void HideTrajectory()
        {
            lineRenderer.positionCount = 0;
            impactPointObj.SetActive(false);
        }
    }
}