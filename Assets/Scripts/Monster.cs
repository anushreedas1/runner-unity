using UnityEngine;

public class Monster : MonoBehaviour
{
    [SerializeField] private Transform player;

    [Header("Character model (optional)")]
    [SerializeField] private CharacterAnimator model;
    [SerializeField] private float modelHeight = 1.2f;
    [SerializeField] private float modelYaw = 0f;

    [Header("How far behind the hero it runs")]
    [Tooltip("On the home screen and in the shop")]
    [SerializeField] private float menuDistance = 4.5f;
    [Tooltip("Behind the camera, so you can't see it")]
    [SerializeField] private float hiddenDistance = 9.5f;
    [Tooltip("Only its head and shoulders show at the bottom of the screen")]
    [SerializeField] private float peekDistance = 5.4f;
    [Tooltip("Right behind you, after a stumble")]
    [SerializeField] private float stumbleDistance = 4f;
    [Tooltip("Fully in view when you are caught")]
    [SerializeField] private float caughtDistance = 3.4f;
    [SerializeField] private float peekAfterSeconds = 20f;

    [Header("Speeds")]
    [SerializeField] private float approachSpeed = 6f;
    [SerializeField] private float caughtRushSpeed = 14f;
    [SerializeField] private float sideFollowSpeed = 8f;

    private float currentDistance;
    private float runTime;
    private Material templateMaterial;
    private bool modelIdle;

    void Start()
    {
        // On a restart the run begins at once, so it starts out of sight. Otherwise it starts on show.
        GameManager gm = GameManager.Instance;
        currentDistance = (gm != null && gm.IsPlaying) ? hiddenDistance : menuDistance;

        if (model != null)
        {
            // Feet on the ground, facing the way the monster runs
            model.transform.localPosition = new Vector3(0f, -modelHeight, 0f);
            model.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
            model.Play(CharacterAnimator.State.Run);
            return;
        }

        // No model: copy the player's material, because that one works in a phone build
        if (player != null)
        {
            Renderer playerRenderer = player.GetComponent<Renderer>();
            if (playerRenderer != null) templateMaterial = playerRenderer.sharedMaterial;
        }

        BuildVisual();
    }

    void Update()
    {
        if (player == null) return;

        GameManager gm = GameManager.Instance;

        float targetDistance = menuDistance;
        float speed = approachSpeed;

        if (gm != null)
        {
            if (gm.IsGameOver)
            {
                targetDistance = caughtDistance;
                speed = caughtRushSpeed;
            }
            else if (gm.IsPlaying)
            {
                runTime += Time.deltaTime;

                if (gm.IsStumbled)
                {
                    targetDistance = stumbleDistance;
                }
                else if (runTime > peekAfterSeconds)
                {
                    // After a while it creeps into view and sways a little
                    targetDistance = peekDistance + Mathf.Sin(Time.time * 1.3f) * 0.35f;
                }
                else
                {
                    // Early in the run it stays out of sight
                    targetDistance = hiddenDistance;
                }
            }
        }

        currentDistance = Mathf.MoveTowards(currentDistance, targetDistance, speed * Time.deltaTime);

        // A little running bob for the simple shape (a model already bobs by itself)
        float bob = model == null ? Mathf.Sin(Time.time * 12f) * 0.1f : 0f;

        Vector3 pos = transform.position;
        pos.z = player.position.z - currentDistance;
        pos.x = Mathf.Lerp(pos.x, player.position.x, sideFollowSpeed * Time.deltaTime);
        pos.y = modelHeight + bob;
        transform.position = pos;

        AnimateModel(gm);
    }

    private void AnimateModel(GameManager gm)
    {
        if (model == null || gm == null) return;

        bool shouldIdle = gm.IsGameOver || !gm.IsPlaying;

        if (shouldIdle != modelIdle)
        {
            model.Play(shouldIdle ? CharacterAnimator.State.Idle : CharacterAnimator.State.Run);
            modelIdle = shouldIdle;
        }

        model.SetRunSpeed(Mathf.Clamp(gm.CurrentSpeed / 9f, 0.8f, 1.8f));
    }

    private void BuildVisual()
    {
        CreatePart(PrimitiveType.Capsule, Vector3.zero, new Vector3(1.6f, 1.2f, 1.6f), new Color(0.55f, 0.05f, 0.05f));
        CreatePart(PrimitiveType.Sphere, new Vector3(-0.35f, 0.6f, 0.7f), Vector3.one * 0.3f, new Color(1f, 0.9f, 0.1f));
        CreatePart(PrimitiveType.Sphere, new Vector3(0.35f, 0.6f, 0.7f), Vector3.one * 0.3f, new Color(1f, 0.9f, 0.1f));
    }

    private void CreatePart(PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;

        Renderer partRenderer = part.GetComponent<Renderer>();
        if (templateMaterial != null)
        {
            Material material = new Material(templateMaterial);
            material.color = color;
            partRenderer.material = material;
        }
        else
        {
            partRenderer.material.color = color;
        }

        Destroy(part.GetComponent<Collider>());
    }
}