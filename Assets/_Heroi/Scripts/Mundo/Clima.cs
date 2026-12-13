using UnityEngine;

namespace Heroi
{
    /// <summary>Névoa da Brumavale (perto do sul) e a noite do acampamento: mexe na luz, no céu e na neblina.</summary>
    public class Clima : MonoBehaviour
    {
        public Light sol;
        public static Clima Atual { get; private set; }
        public bool noite;

        Color _fogCor, _ambCeu, _ambMeio, _ambChao, _solCor;
        float _fogIni, _fogFim, _solInt;
        Quaternion _solRot;
        Material _ceu;
        Color _ceuTopo, _ceuMeio, _ceuHor;
        float _k, _kNoite;

        void Awake()
        {
            Atual = this;
            _fogCor = RenderSettings.fogColor; _fogIni = RenderSettings.fogStartDistance; _fogFim = RenderSettings.fogEndDistance;
            _ambCeu = RenderSettings.ambientSkyColor; _ambMeio = RenderSettings.ambientEquatorColor; _ambChao = RenderSettings.ambientGroundColor;
            if (sol) { _solCor = sol.color; _solInt = sol.intensity; _solRot = sol.transform.rotation; }
            _ceu = RenderSettings.skybox;
            if (_ceu && _ceu.HasProperty("_CorTopo")) { _ceu = new Material(_ceu); RenderSettings.skybox = _ceu; _ceuTopo = _ceu.GetColor("_CorTopo"); _ceuMeio = _ceu.GetColor("_CorMeio"); _ceuHor = _ceu.GetColor("_CorHorizonte"); }
        }

        void Update()
        {
            var d = Dario.Atual;
            if (d == null) return;
            float z = d.transform.position.z, x = d.transform.position.x;
            // névoa: Brumavale (sul) e o bosque (oeste)
            float alvo = x > 900f ? 0f : Mathf.Max(Mathf.Clamp01((z - 400f) / 50f), 0.5f * Mathf.Clamp01((-x - 120f) / 60f) * Mathf.Clamp01((z - 80f) / 60f));
            _k = Mathf.MoveTowards(_k, alvo, Time.deltaTime * 0.3f);
            _kNoite = Mathf.MoveTowards(_kNoite, noite ? 1f : 0f, Time.deltaTime * 0.8f);

            Color nevoa = new(0.66f, 0.72f, 0.68f), noiteCor = new(0.10f, 0.12f, 0.25f);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(_fogCor, nevoa, _k), noiteCor, _kNoite);
            RenderSettings.fogStartDistance = Mathf.Lerp(_fogIni, 8f, _k);
            RenderSettings.fogEndDistance = Mathf.Lerp(Mathf.Lerp(_fogFim, 120f, _k), 160f, _kNoite);
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(_ambCeu, new Color(0.6f, 0.66f, 0.66f), _k), new Color(0.16f, 0.2f, 0.4f), _kNoite);
            RenderSettings.ambientEquatorColor = Color.Lerp(_ambMeio, new Color(0.12f, 0.14f, 0.26f), _kNoite);
            RenderSettings.ambientGroundColor = Color.Lerp(_ambChao, new Color(0.06f, 0.06f, 0.1f), _kNoite);
            if (sol)
            {
                sol.color = Color.Lerp(Color.Lerp(_solCor, new Color(0.9f, 0.95f, 0.9f), _k), new Color(0.55f, 0.62f, 1f), _kNoite);
                sol.intensity = Mathf.Lerp(Mathf.Lerp(_solInt, _solInt * 0.6f, _k), 0.25f, _kNoite);
            }
            if (_ceu && _ceu.HasProperty("_CorTopo"))
            {
                _ceu.SetColor("_CorTopo", Color.Lerp(Color.Lerp(_ceuTopo, new Color(0.42f, 0.5f, 0.52f), _k), new Color(0.04f, 0.06f, 0.18f), _kNoite));
                _ceu.SetColor("_CorMeio", Color.Lerp(Color.Lerp(_ceuMeio, new Color(0.6f, 0.66f, 0.64f), _k), new Color(0.08f, 0.1f, 0.26f), _kNoite));
                _ceu.SetColor("_CorHorizonte", Color.Lerp(Color.Lerp(_ceuHor, new Color(0.7f, 0.76f, 0.72f), _k), new Color(0.16f, 0.18f, 0.36f), _kNoite));
            }
        }
    }
}
