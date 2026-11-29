
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine.InputSystem;

public class GoalkeeperAgent : Agent
{
    [Header("References")]
    [SerializeField] private Rigidbody ball;

    [Header("Goalkeeper Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float moveLimit = 0.75f;

    [Header("Ball Settings")]
    [SerializeField] private float ballSpeed = 3f;
    [SerializeField] private float shootRange = 0.7f;
    [SerializeField] private float spawnRange = 0.5f;
    [SerializeField] private float goalZ = 2.1f;
    [SerializeField] private float episodeDuration = 5f;

    private Rigidbody rb;
    private Vector3 keeperStart;
    private Vector3 ballStart;
    private float elapsedTime;
    private bool episodeFinished;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();

        keeperStart = transform.localPosition;
        ballStart = ball.transform.localPosition;
    }

    public override void OnEpisodeBegin()
    {
        episodeFinished = false;
        elapsedTime = 0f;

        // Reset posisi goalkeeper
        transform.localPosition = keeperStart;

        // Reset bola
        ball.linearVelocity = Vector3.zero;
        ball.angularVelocity = Vector3.zero;

        ball.transform.localPosition = ballStart +
            new Vector3(
                Random.Range(-spawnRange, spawnRange),
                0f,
                0f
            );

        // Tentukan arah tembakan secara acak
        Vector3 targetPosition = new Vector3(
            Random.Range(-shootRange, shootRange),
            ballStart.y,
            goalZ
        );

        Vector3 direction =
            targetPosition - ball.transform.localPosition;

        direction.y = 0f;

        // Tembakkan bola menuju gawang
        ball.linearVelocity =
            transform.parent.TransformDirection(
                direction.normalized * ballSpeed
            );
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        Vector3 ballPosition = ball.transform.localPosition;
        Vector3 ballVelocity =
            transform.parent.InverseTransformDirection(
                ball.linearVelocity
            );

        // Observation 1: posisi goalkeeper
        sensor.AddObservation(
            transform.localPosition.x / moveLimit
        );

        // Observation 2-3: posisi relatif bola
        sensor.AddObservation(
            ballPosition.x - transform.localPosition.x
        );

        sensor.AddObservation(
            ballPosition.z - transform.localPosition.z
        );

        // Observation 4-5: velocity bola
        sensor.AddObservation(ballVelocity.x / ballSpeed);
        sensor.AddObservation(ballVelocity.z / ballSpeed);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (episodeFinished)
            return;

        float moveX = Mathf.Clamp(
            actions.ContinuousActions[0], -1f, 1f
        );

        Vector3 nextPosition = transform.localPosition;

        nextPosition.x +=
            moveX * moveSpeed * Time.fixedDeltaTime;

        nextPosition.x = Mathf.Clamp(
            nextPosition.x, -moveLimit, moveLimit
        );

        rb.MovePosition(
            transform.parent.TransformPoint(nextPosition)
        );
    }

    private void FixedUpdate()
    {
        if (episodeFinished || ball == null)
            return;

        elapsedTime += Time.fixedDeltaTime;

        // Episode gagal jika bola melewati arena
        if (ball.transform.localPosition.z > goalZ + 0.5f ||
            ball.transform.localPosition.y < -1f ||
            Mathf.Abs(ball.transform.localPosition.x) > 3f ||
            elapsedTime >= episodeDuration)
        {
            FinishEpisode(-1f);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.rigidbody == ball)
        {
            // Berhasil menahan bola
            FinishEpisode(1f);
        }
    }

    public void OnGoalScored()
    {
        // Goalkeeper kebobolan
        FinishEpisode(-1f);
    }

    private void FinishEpisode(float reward)
    {
        if (episodeFinished)
            return;

        episodeFinished = true;

        AddReward(reward);
        EndEpisode();
    }

    public override void Heuristic(
        in ActionBuffers actionsOut)
    {
        float horizontal = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed ||
                Keyboard.current.leftArrowKey.isPressed)
            {
                horizontal = -1f;
            }

            if (Keyboard.current.dKey.isPressed ||
                Keyboard.current.rightArrowKey.isPressed)
            {
                horizontal = 1f;
            }
        }

        ActionSegment<float> actions = actionsOut.ContinuousActions;
        actions[0] = horizontal;
    }
}