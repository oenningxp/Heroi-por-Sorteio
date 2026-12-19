using UnityEngine;

namespace Heroi
{
    /// <summary>Mantém o arco de luz em pé e virado para onde o braço do arco aponta.</summary>
    public class ArcoMira : MonoBehaviour
    {
        public Transform mao, peito;

        void LateUpdate()
        {
            if (!mao || !peito) return;
            Vector3 mira = mao.position - peito.position; mira.y = 0f;
            if (mira.sqrMagnitude < 0.0001f) return;
            mira.Normalize();
            transform.position = mao.position;
            transform.rotation = Quaternion.LookRotation(Vector3.Cross(mira, Vector3.up), Vector3.up);
        }
    }
}
