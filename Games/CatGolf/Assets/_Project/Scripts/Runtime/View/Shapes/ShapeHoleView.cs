using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.View
{
    /// <summary>열린 홀을 도형으로만 그린다. 상태를 읽기만 한다. 정식 그림이 들어오면 지운다.</summary>
    public sealed class ShapeHoleView : MonoBehaviour
    {
        [SerializeField] private HoleRunner _runner;
        [SerializeField] private AimPad _pad;
        [SerializeField] private HoleFraming _framing;
        [SerializeField] private FeelSettingsAsset _feel;
        [SerializeField] private Material _material;

        private ShapeSprites _shapes;
        private ShapeRoom _room;
        private ShapeAim _aim;
        private ShapeActors _actors;
        private ShapeFinger _finger;
        private HolePlay _drawn;

        private void Awake()
        {
            _shapes = new ShapeSprites();
            Camera view = _framing.GetComponent<Camera>();
            view.backgroundColor = ShapePalette.Outside;
            _finger = new ShapeFinger(_shapes, transform, _material, view, _feel.CancelDistance);
        }

        private void LateUpdate()
        {
            if (_runner.Play == null) return;
            if (_drawn != _runner.Play) Rebuild();
            _aim.Draw();
            _actors.Draw(Time.deltaTime);
            _finger.Draw(_runner, _pad);
        }

        private void OnDestroy()
        {
            _shapes.Dispose();
        }

        private void Rebuild()
        {
            if (_drawn != null)
            {
                Destroy(_room.Root.gameObject);
                Destroy(_aim.Root.gameObject);
                Destroy(_actors.Root.gameObject);
            }

            _drawn = _runner.Play;
            _room = new ShapeRoom(_shapes, transform, _material, _drawn.Field.Hole, _drawn.Field.Tuning);
            _aim = new ShapeAim(_shapes, transform, _material, _drawn);
            _actors = new ShapeActors(_shapes, transform, _material, _drawn);
            _framing.LookAt(_drawn.Field.Hole);
        }
    }
}
