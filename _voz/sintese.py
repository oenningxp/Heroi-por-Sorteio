import json, wave, sys, os, hashlib
from piper import PiperVoice, SynthesisConfig
M = "/mnt/user-data/uploads/HeroiPorSorteioUnity/_voz/modelos/"
FEM = {"Celestina","Hilda","Lira","Caravaneira Duna","Mestra Brasa","Mirabel","Guia Nevasca","Prefeita Garoa","Dançarina Brisa","Anciã Folha","Joqueta Miragem","Condessa Valéria","Pescadora Maré","Capitã Bigorna","Madame Ponteira","Escrivã","Caçadora Fuligem","Governanta Rosa","Erva-Doce","Fazendeira Nina","Rubi","Almirante Maresia"}
# voz e ritmo de cada homem (length_scale > 1 = mais devagar)
FIXO = {
 "Dario": ("faber", 1.0), "Rei Aldemar III": ("jeff", 1.12), "Aldemar": ("jeff", 1.12), "Sir Protocolo": ("cadu", 1.08),
 "Ignatius Atchim": ("edresson", 0.95), "Mestre Bordão": ("cadu", 1.15), "Mortimer": ("jeff", 1.25), "Ouraxes": ("edresson", 1.05),
 "Gorgo": ("jeff", 1.3), "Rei Demônio": ("cadu", 1.25), "Morto-vivo grevista": ("edresson", 1.2),
}
vozes = {n: PiperVoice.load(M + f"pt_BR-{n}-{'low' if n=='edresson' else 'medium'}.onnx") for n in ["faber","cadu","jeff","edresson"]}
falas = json.load(open("falas.json", encoding="utf-8"))
os.makedirs("wav", exist_ok=True)
fem = {}
for id_, f in falas.items():
    quem = f["quem"]; texto = f["texto"]
    if quem in FEM: fem[id_] = f; continue
    if quem in FIXO: v, ls = FIXO[quem]
    else:
        h = int(hashlib.md5(quem.encode()).hexdigest(), 16)
        v = ["cadu","jeff","edresson","faber"][h % 4]; ls = [0.95, 1.0, 1.05, 1.1][(h >> 4) % 4]
    cfg = SynthesisConfig(length_scale=ls, noise_scale=0.6, noise_w_scale=0.75)
    with wave.open(f"wav/{id_}.wav", "wb") as w:
        vozes[v].synthesize_wav(texto, w, syn_config=cfg)
json.dump(fem, open("femininas.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("homens:", len(falas) - len(fem), "mulheres:", len(fem))
