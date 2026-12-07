using UnityEngine;

/// <summary>
/// Vance: camina libremente por los pasillos con el joystick (o W A S D).
/// No atraviesa muros ni entra a la casa de los guardianes; el túnel de la fila 7
/// lo lleva de un lado al otro. Al cambiar de casilla avisa a GameSession para
/// recoger rimoras y mydras.
/// En la vista aérea se ve su sprite animado; en primera persona se oculta.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Tooltip("Velocidad constante en casillas por segundo (sin aceleración: anti-mareo).")]
    public float moveSpeed = 2.6f;
    [Tooltip("Radio del cuerpo de Vance para chocar con los muros.")]
    public float radius = 0.28f;

    public Vector2Int Cell { get; private set; }
    /// Dirección cardinal en la que camina (columna, fila). Lo usan los guardianes.
    public Vector2Int Facing { get; private set; } = new Vector2Int(-1, 0);

    SpriteBillboard avatar;
    MazeBuilder maze;
    bool avatarVisible = true;

    void EnsureAvatar()
    {
        if (avatar != null || maze == null || maze.vanceIdle == null) return;
        avatar = SpriteBillboard.Create("Vance_Sprite", transform, maze.spriteMaterial, maze.vanceIdle, 6, 0.95f);
        avatar.transform.localPosition = Vector3.up * 0.48f;
        avatar.gameObject.SetActive(avatarVisible);
    }

    public void SetAvatarVisible(bool visible)
    {
        avatarVisible = visible;
        if (avatar != null) avatar.gameObject.SetActive(visible);
    }

    public void ResetToStart()
    {
        maze = MazeBuilder.Instance != null ? MazeBuilder.Instance : FindObjectOfType<MazeBuilder>();
        transform.position = MazeBuilder.CellToWorld(MazeBuilder.StartCol, MazeBuilder.StartRow);
        Cell = new Vector2Int(MazeBuilder.StartCol, MazeBuilder.StartRow);
        Facing = new Vector2Int(-1, 0);
        EnsureAvatar();
    }

    void Update()
    {
        if (maze == null) return;
        EnsureAvatar();

        Vector2 input = TouchControls.Move;
        float yaw = VRHeadRig.Main != null ? VRHeadRig.Main.transform.eulerAngles.y : 0f;
        Quaternion basis = Quaternion.Euler(0f, yaw, 0f);
        Vector3 wish = basis * new Vector3(input.x, 0f, input.y);
        Vector3 step = wish * (moveSpeed * Time.deltaTime);

        if (step.sqrMagnitude > 0f)
        {
            // Se mueve por ejes separados para "resbalar" a lo largo de los muros.
            Vector3 p = transform.position;
            Vector3 tryX = p + new Vector3(step.x, 0f, 0f);
            if (Fits(tryX)) p = tryX;
            Vector3 tryZ = p + new Vector3(0f, 0f, step.z);
            if (Fits(tryZ)) p = tryZ;
            transform.position = maze.WrapTunnel(p);

            Facing = Mathf.Abs(wish.x) > Mathf.Abs(wish.z)
                ? new Vector2Int(wish.x > 0 ? 1 : -1, 0)
                : new Vector2Int(0, wish.z > 0 ? -1 : 1); // +Z = fila anterior
        }

        Vector2Int cell = MazeBuilder.WorldToCell(transform.position);
        cell.x = ((cell.x % maze.Width) + maze.Width) % maze.Width;
        if (cell != Cell)
        {
            Cell = cell;
            if (GameSession.Instance != null) GameSession.Instance.OnPlayerEnteredCell(cell);
        }

        AnimateAvatar(wish);
    }

    /// ¿Cabe el cuerpo de Vance (un cuadrado de lado 2 x radius) en esta posición?
    bool Fits(Vector3 p)
    {
        for (int i = 0; i < 4; i++)
        {
            float x = p.x + ((i & 1) == 0 ? -radius : radius);
            float z = p.z + ((i & 2) == 0 ? -radius : radius);
            Vector2Int c = MazeBuilder.WorldToCell(new Vector3(x, 0f, z));
            if (!maze.IsWalkableForPlayer(c.x, c.y)) return false;
        }
        return true;
    }

    void AnimateAvatar(Vector3 wish)
    {
        if (avatar == null || !avatarVisible || VRHeadRig.Main == null) return;

        if (wish.sqrMagnitude < 0.01f)
        {
            avatar.SetSheet(maze.vanceIdle, 6, 8f, false);
            return;
        }

        Transform cam = VRHeadRig.Main.transform;
        Vector3 toCam = cam.position - transform.position; toCam.y = 0f; toCam.Normalize();
        Vector3 dir = wish.normalized;
        float facing = Vector3.Dot(dir, toCam);
        if (facing > 0.5f) avatar.SetSheet(maze.vanceWalkDown, 8, 12f, false);       // viene hacia la cámara
        else if (facing < -0.5f) avatar.SetSheet(maze.vanceWalkUp, 8, 12f, false);   // se aleja
        else
        {
            // vance_walk_side mira a la derecha de la pantalla.
            bool goingLeft = Vector3.Dot(dir, cam.right) < 0f;
            avatar.SetSheet(maze.vanceWalkSide, 10, 14f, goingLeft);
        }
    }
}
