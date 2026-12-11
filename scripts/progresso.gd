extends Node
## Progresso do jogo (autoload "Progresso"): nível, habilidades, equipamentos, mochila,
## diário de missões, capítulos, viagem entre reinos e salvar/carregar.

signal subiu_nivel(nivel: int)
signal missoes_mudaram

const SAVE := "user://save_%d.json"

# ------------------------------------------------------------------ reinos e capítulos
## cena: "pedraluz" usa a cena do prólogo; o resto usa a cena genérica de reino com o script do capítulo.
const REINOS := {
	"pedraluz": {"nome": "Pedraluz", "cap": 0, "mapa": Vector2(0.50, 0.55)},
	"brumavale": {"nome": "Brumavale", "cap": 1, "mapa": Vector2(0.22, 0.62)},
	"ferrovento": {"nome": "Ferrovento", "cap": 2, "mapa": Vector2(0.30, 0.25)},
	"mares": {"nome": "Marés de Coral", "cap": 3, "mapa": Vector2(0.80, 0.70)},
	"solcaldo": {"nome": "Areias de Solcaldo", "cap": 4, "mapa": Vector2(0.70, 0.88)},
	"bosque": {"nome": "Bosque Sussurrante", "cap": 5, "mapa": Vector2(0.15, 0.85)},
	"picos": {"nome": "Picos de Cinza", "cap": 7, "mapa": Vector2(0.62, 0.18)},
	"gelo": {"nome": "Gelo-Eterno", "cap": 8, "mapa": Vector2(0.45, 0.06)},
	"rubro": {"nome": "Vale Rubro", "cap": 9, "mapa": Vector2(0.88, 0.38)},
	"crepusculo": {"nome": "Castelo do Crepúsculo", "cap": 10, "mapa": Vector2(0.92, 0.12)},
}
const TITULOS := {
	1: "A ponte dos formulários", 2: "O ferreiro de cajados", 3: "Mar de enjoo", 4: "O tesouro que dá alergia",
	5: "O festival da floresta", 6: "Pedraluz em pânico", 7: "O vulcão resfriado", 8: "O inverno atrasado",
	9: "O baile sem sangue", 10: "Os portões em greve", 11: "O Rei Demônio",
}

# ------------------------------------------------------------------ habilidades
## area: espada / cura / magia / defesa. O Dario aprende qualquer uma; cada companheira só a da própria área.
const HABILIDADES := {
	"corte_duplo": {"nome": "Corte Duplo", "area": "espada", "desc": "Golpes da sequência causam +15% de dano.", "custo": 1},
	"carga_rapida": {"nome": "Carga Rápida", "area": "espada", "desc": "O golpe carregado enche 40% mais rápido.", "custo": 1},
	"estocada_relampago": {"nome": "Estocada Relâmpago", "area": "espada", "desc": "A estocada avança mais e causa +30% de dano.", "custo": 2},
	"sorte_grande": {"nome": "Sorte Grande", "area": "espada", "desc": "+10% de chance de crítico. Achados de moedas rendem mais.", "custo": 2},
	"rolamento_agil": {"nome": "Rolamento Ágil", "area": "espada", "desc": "Invulnerável por mais tempo no rolamento.", "custo": 1},
	"primeiros_socorros": {"nome": "Primeiros Socorros", "area": "cura", "desc": "Fora de combate, recupera vida aos poucos.", "custo": 1},
	"cura_maior": {"nome": "Cura Maior", "area": "cura", "desc": "As curas da Celestina curam 50% a mais.", "custo": 1},
	"bencao_rapida": {"nome": "Bênção Rápida", "area": "cura", "desc": "A Celestina cura com 30% menos espera.", "custo": 1},
	"ressurreicao_expressa": {"nome": "Ressurreição Expressa", "area": "cura", "desc": "Reviver sai pela metade do preço. (Ela reclama.)", "custo": 2},
	"carga_veloz": {"nome": "Carga Veloz", "area": "magia", "desc": "O Cataclisma carrega 30% mais rápido.", "custo": 1},
	"cataclisma_maior": {"nome": "Cataclisma Maior", "area": "magia", "desc": "O Cataclisma pega uma área maior.", "custo": 2},
	"cajadada_arcana": {"nome": "Cajadada Arcana", "area": "magia", "desc": "Cajadadas causam o triplo de dano.", "custo": 1},
	"pele_de_pedra": {"nome": "Pele de Pedra", "area": "defesa", "desc": "Recebe 15% menos dano.", "custo": 1},
	"ronco_profundo": {"nome": "Ronco Profundo", "area": "defesa", "desc": "O ronco dura 3 segundos a mais.", "custo": 1},
	"sono_leve": {"nome": "Sono Leve", "area": "defesa", "desc": "O ronco volta 5 segundos mais cedo.", "custo": 1},
	"couro_grosso": {"nome": "Couro Grosso", "area": "defesa", "desc": "+30% de vida máxima.", "custo": 2},
}
const AREA_DE := {"Celestina": "cura", "Lira": "magia", "Hilda": "defesa"}

# ------------------------------------------------------------------ itens
## tipo: arma / armadura / amuleto / consumivel / missao
const ITENS := {
	"espada_velha": {"nome": "Espada Entortada", "tipo": "arma", "atk": 0, "preco": 0, "desc": "A espada do prólogo. Entortou num javali."},
	"espada_ferro": {"nome": "Espada de Ferro", "tipo": "arma", "atk": 6, "preco": 60, "desc": "Reta. Uma novidade."},
	"espada_anã": {"nome": "Lâmina Anã", "tipo": "arma", "atk": 14, "preco": 180, "desc": "Forjada em Ferrovento. Pesada e honesta."},
	"espada_coral": {"nome": "Sabre de Coral", "tipo": "arma", "atk": 22, "preco": 320, "desc": "Cheira a maresia."},
	"espada_solar": {"nome": "Cimitarra Solar", "tipo": "arma", "atk": 32, "preco": 520, "desc": "Esquenta no sol. Cuidado ao segurar."},
	"espada_heroi": {"nome": "Espada do Herói Sorteado", "tipo": "arma", "atk": 45, "preco": 0, "desc": "Feita pelos anões com o nome do Dario escrito errado."},
	"gibao": {"nome": "Gibão de Couro", "tipo": "armadura", "def": 4, "preco": 50, "desc": "Protege um pouco. Fede um pouco."},
	"cota_malha": {"nome": "Cota de Malha", "tipo": "armadura", "def": 10, "preco": 200, "desc": "Faz barulho. Muito barulho."},
	"armadura_gelo": {"nome": "Armadura de Gelo-Eterno", "tipo": "armadura", "def": 18, "preco": 450, "desc": "Não derrete. Não esquenta também."},
	"trevo": {"nome": "Trevo de Quatro Folhas", "tipo": "amuleto", "sorte": 5, "preco": 80, "desc": "+5% de crítico. O Dario já tinha sorte, agora é exagero."},
	"moeda_furada": {"nome": "Moeda Furada", "tipo": "amuleto", "sorte": 8, "preco": 0, "desc": "Da Celestina. Ela quer de volta."},
	"pocao": {"nome": "Poção de Cura", "tipo": "consumivel", "cura": 50, "preco": 15, "desc": "Cura 50 de vida."},
	"pao": {"nome": "Pão de Pedraluz", "tipo": "consumivel", "cura": 20, "preco": 5, "desc": "Cura 20. Duro como javali."},
	"elixir": {"nome": "Elixir Real", "tipo": "consumivel", "cura": 999, "preco": 60, "desc": "Cura tudo. Gosto de moeda."},
	"carimbo": {"nome": "Carimbo", "tipo": "missao", "preco": 0, "desc": "Um dos 7 carimbos que o Sir Protocolo exige."},
	"cajado_lendario": {"nome": "Cajado Lendário do Bordão", "tipo": "missao", "preco": 0, "desc": "Leve, resistente, bate forte. A Lira ama."},
}

# ------------------------------------------------------------------ estado
var nivel := 1
var xp := 0
var pontos := {"Dario": 0, "Celestina": 0, "Lira": 0, "Hilda": 0}
var habilidades := {"Dario": [], "Celestina": [], "Lira": [], "Hilda": []}
var equipado := {"arma": "espada_velha", "armadura": "", "amuleto": ""}
var mochila := {"pocao": 2, "espada_velha": 1}
var missoes := {}            # id -> {titulo, desc, objetivo, estado, principal, cap}
var capitulos_feitos: Array = []
var flags := {}
var dia := 1
var reino := "pedraluz"
var destino := ""            # reino para onde está viajando (lido pela cena de reino)
var chegada = null           # Vector3 onde aparecer ao chegar (null = entrada do reino)

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS

# ------------------------------------------------------------------ nível
func xp_para(n: int) -> int:
	return int(60.0 + 45.0 * pow(float(n), 1.35))

func ganhar_xp(qtd: int) -> void:
	if qtd <= 0:
		return
	xp += qtd
	while xp >= xp_para(nivel):
		xp -= xp_para(nivel)
		nivel += 1
		Jogo.nivel = nivel
		Som.efeito("nivel", 0.0, 0.0)
		for k in pontos:
			pontos[k] += 1
		Jogo.aviso("NÍVEL %d!" % nivel, Color(0.6, 1.0, 0.7), 64, 1.4)
		Jogo.toast("+1 ponto de habilidade para cada um do grupo (menu > Habilidades)", Color(0.7, 1, 0.8))
		subiu_nivel.emit(nivel)
		aplicar_status()

## Atualiza vida, dano e sorte do Dario conforme nível, equipamento e habilidades.
func aplicar_status() -> void:
	var j := Jogo.jogador
	if j == null:
		return
	var vmax := 100.0 + 12.0 * (nivel - 1) + float(item_atrib("armadura", "def")) * 3.0
	var proporcao := float(j.get("vida")) / maxf(float(j.get("vida_max")), 1.0)
	j.set("vida_max", vmax)
	j.set("vida", clampf(vmax * proporcao, 1.0, vmax))
	j.set("chance_critico", 0.2 + float(item_atrib("amuleto", "sorte")) / 100.0 + (0.1 if tem("Dario", "sorte_grande") else 0.0))
	Jogo.vida("Dario", float(j.get("vida")), vmax, Color(0.5, 0.85, 0.5))
	var h := Jogo.tanque
	if h and is_instance_valid(h):
		var hmax := (260.0 + 20.0 * (nivel - 1)) * (1.3 if tem("Hilda", "couro_grosso") else 1.0)
		h.set("vida_max", hmax)
		h.set("vida", minf(float(h.get("vida")), hmax))
		Jogo.vida("Hilda", float(h.get("vida")), hmax, Color(0.95, 0.6, 0.4))

## Multiplicador do dano do Dario.
func mult_dano() -> float:
	return 1.0 + 0.07 * (nivel - 1) + float(item_atrib("arma", "atk")) / 40.0

## Quanto do dano recebido passa (defesa).
func mult_defesa() -> float:
	var d := 1.0 - minf(float(item_atrib("armadura", "def")) / 60.0, 0.5)
	if tem("Dario", "pele_de_pedra"):
		d *= 0.85
	return d

func item_atrib(slot: String, atrib: String) -> int:
	var id: String = equipado.get(slot, "")
	if id == "" or not ITENS.has(id):
		return 0
	return int(ITENS[id].get(atrib, 0))

# ------------------------------------------------------------------ habilidades
func tem(quem: String, id: String) -> bool:
	return id in habilidades.get(quem, [])

func pode_aprender(quem: String, id: String) -> bool:
	var h: Dictionary = HABILIDADES[id]
	if tem(quem, id):
		return false
	if quem != "Dario" and AREA_DE.get(quem, "") != h["area"]:
		return false
	return int(pontos.get(quem, 0)) >= int(h["custo"])

func aprender(quem: String, id: String) -> bool:
	if not pode_aprender(quem, id):
		return false
	pontos[quem] -= int(HABILIDADES[id]["custo"])
	habilidades[quem].append(id)
	aplicar_status()
	return true

# ------------------------------------------------------------------ mochila
func dar_item(id: String, qtd: int = 1) -> void:
	mochila[id] = int(mochila.get(id, 0)) + qtd
	if qtd > 0 and ITENS.has(id):
		Jogo.toast("+%d %s" % [qtd, ITENS[id]["nome"]], Color(0.9, 0.95, 1.0))

func tirar_item(id: String, qtd: int = 1) -> bool:
	if int(mochila.get(id, 0)) < qtd:
		return false
	mochila[id] -= qtd
	if mochila[id] <= 0:
		mochila.erase(id)
	return true

func qtd(id: String) -> int:
	return int(mochila.get(id, 0))

func usar(id: String) -> bool:
	var it: Dictionary = ITENS.get(id, {})
	if it.is_empty():
		return false
	match String(it["tipo"]):
		"consumivel":
			var j := Jogo.jogador
			if j == null or bool(j.get("morto")) or not tirar_item(id):
				return false
			j.call("curar", float(it["cura"]))
			return true
		"arma", "armadura", "amuleto":
			equipado[it["tipo"]] = id
			aplicar_status()
			Jogo.toast("Equipado: " + String(it["nome"]), Color(0.9, 0.95, 1.0))
			return true
	return false

func comprar(id: String) -> bool:
	var preco := int(ITENS[id]["preco"])
	if Jogo.moedas < preco:
		return false
	Jogo.ganhar_moedas(-preco)
	dar_item(id)
	return true

# ------------------------------------------------------------------ missões (diário)
func missao(id: String, titulo: String, objetivo: String, principal: bool = true, cap: int = -1) -> void:
	if missoes.has(id) and missoes[id]["estado"] == "feita":
		return
	var nova := not missoes.has(id)
	missoes[id] = {"titulo": titulo, "objetivo": objetivo, "estado": "ativa", "principal": principal,
		"cap": cap if cap >= 0 else capitulo_atual()}
	if nova:
		Jogo.toast(("Nova missão: " if principal else "Missão secundária: ") + titulo, Color(1, 0.9, 0.55) if principal else Color(0.75, 0.9, 1.0))
	if principal:
		Jogo.objetivo(objetivo)
	missoes_mudaram.emit()

func objetivo(id: String, texto: String) -> void:
	if not missoes.has(id):
		return
	missoes[id]["objetivo"] = texto
	if missoes[id]["principal"]:
		Jogo.objetivo(texto)
	missoes_mudaram.emit()

func concluir(id: String, xp_ganho: int = 40, moedas_ganhas: int = 0) -> void:
	if not missoes.has(id) or missoes[id]["estado"] == "feita":
		return
	missoes[id]["estado"] = "feita"
	Jogo.aviso("Missão concluída: " + String(missoes[id]["titulo"]), Color(1, 0.88, 0.45), 36, 1.6)
	if moedas_ganhas > 0:
		Jogo.ganhar_moedas(moedas_ganhas)
	ganhar_xp(xp_ganho)
	missoes_mudaram.emit()

func feita(id: String) -> bool:
	return missoes.has(id) and missoes[id]["estado"] == "feita"

func ativa(id: String) -> bool:
	return missoes.has(id) and missoes[id]["estado"] == "ativa"

func capitulo_atual() -> int:
	return int(REINOS.get(reino, {}).get("cap", 0))

# ------------------------------------------------------------------ capítulos e mapa
func concluir_capitulo(n: int) -> void:
	if not n in capitulos_feitos:
		capitulos_feitos.append(n)
	salvar(0)

func cap_feito(n: int) -> bool:
	return n in capitulos_feitos

## Reinos que aparecem no mapa para viajar.
func reino_liberado(id: String) -> bool:
	var cap := int(REINOS[id]["cap"])
	if id == "pedraluz":
		return true
	if Jogo.etapa < 10:
		return false
	if cap >= 1 and cap <= 5:
		return true
	var livres_feitos := true
	for c in [1, 2, 3, 4, 5]:
		if not cap_feito(c):
			livres_feitos = false
	if not livres_feitos:
		return false
	if cap == 7:
		return cap_feito(6)
	return cap_feito(cap - 1)

## Próximo capítulo da história (para o diário e o mapa).
func proximo_capitulo() -> int:
	for c in [1, 2, 3, 4, 5]:
		if not cap_feito(c):
			return -1    # vários livres
	for c in range(6, 12):
		if not cap_feito(c):
			return c
	return 0

func viajar(id: String, pos = null) -> void:
	if not REINOS.has(id):
		return
	destino = id
	chegada = pos
	Jogo.combate = false
	Jogo.isca = null
	Jogo.tanque = null
	await Jogo.carregar(REINOS[id]["nome"])
	reino = id
	Engine.time_scale = 1.0
	get_tree().paused = false
	if id == "pedraluz":
		get_tree().change_scene_to_file("res://cenas/pedraluz.tscn")
	else:
		get_tree().change_scene_to_file("res://cenas/reino.tscn")
	await get_tree().process_frame
	await get_tree().process_frame
	Jogo.carregado(1.0)

# ------------------------------------------------------------------ dias
## Descansar: novo dia, cura todo mundo e a Lira volta a ter magia.
func descansar() -> void:
	dia += 1
	var j := Jogo.jogador
	if j:
		j.set("vida", j.get("vida_max"))
		Jogo.vida("Dario", float(j.get("vida")), float(j.get("vida_max")), Color(0.5, 0.85, 0.5))
	if Jogo.tanque and is_instance_valid(Jogo.tanque):
		Jogo.tanque.call("curar", 9999.0)
	if Jogo.grupo_no and is_instance_valid(Jogo.grupo_no):
		Jogo.grupo_no.call("novo_dia")
	else:
		Jogo.cataclisma_usado = false
	salvar(0)

# ------------------------------------------------------------------ salvar / carregar
func existe_save(slot: int = 0) -> bool:
	return FileAccess.file_exists(SAVE % slot)

func dados() -> Dictionary:
	var pos := Vector3.ZERO
	if Jogo.jogador and is_instance_valid(Jogo.jogador):
		pos = Jogo.jogador.global_position
	return {
		"versao": 1, "nivel": nivel, "xp": xp, "pontos": pontos, "habilidades": habilidades,
		"equipado": equipado, "mochila": mochila, "missoes": missoes, "capitulos": capitulos_feitos,
		"flags": flags, "dia": dia, "reino": reino, "pos": [pos.x, pos.y, pos.z],
		"etapa": Jogo.etapa, "moedas": Jogo.moedas, "membros": Jogo.membros, "cataclisma_usado": Jogo.cataclisma_usado,
		"data": Time.get_datetime_string_from_system(),
	}

func salvar(slot: int = 0) -> bool:
	if "teste" in OS.get_cmdline_user_args() and slot != 9:
		return false
	var f := FileAccess.open(SAVE % slot, FileAccess.WRITE)
	if f == null:
		return false
	f.store_string(JSON.stringify(dados(), "\t"))
	f.close()
	if slot == 0:
		Jogo.toast("Jogo salvo.", Color(0.8, 0.9, 1.0))
	return true

func resumo_save(slot: int) -> String:
	if not existe_save(slot):
		return "(vazio)"
	var d = JSON.parse_string(FileAccess.get_file_as_string(SAVE % slot))
	if typeof(d) != TYPE_DICTIONARY:
		return "(corrompido)"
	return "Nível %d • %s • %d moedas • %s" % [int(d.get("nivel", 1)), REINOS.get(d.get("reino", "pedraluz"), {}).get("nome", "?"), int(d.get("moedas", 0)), String(d.get("data", "")).replace("T", " ")]

## Lê o save e já viaja para onde parou.
func carregar(slot: int = 0) -> bool:
	if not existe_save(slot):
		return false
	var d = JSON.parse_string(FileAccess.get_file_as_string(SAVE % slot))
	if typeof(d) != TYPE_DICTIONARY:
		return false
	aplicar_dados(d)
	var p: Array = d.get("pos", [0, 0, 0])
	viajar(reino, Vector3(p[0], p[1] + 0.3, p[2]))
	return true

func aplicar_dados(d: Dictionary) -> void:
	nivel = int(d.get("nivel", 1))
	xp = int(d.get("xp", 0))
	pontos = d.get("pontos", pontos)
	habilidades = d.get("habilidades", habilidades)
	equipado = d.get("equipado", equipado)
	mochila = {}
	for k in d.get("mochila", {}):
		mochila[k] = int(d["mochila"][k])
	missoes = d.get("missoes", {})
	capitulos_feitos = []
	for c in d.get("capitulos", []):
		capitulos_feitos.append(int(c))
	flags = d.get("flags", {})
	dia = int(d.get("dia", 1))
	reino = String(d.get("reino", "pedraluz"))
	Jogo.nivel = nivel
	Jogo.etapa = int(d.get("etapa", 0))
	Jogo.moedas = int(d.get("moedas", 0))
	Jogo.membros = d.get("membros", [])
	Jogo.cataclisma_usado = bool(d.get("cataclisma_usado", false))

## Começa do zero.
func novo_jogo() -> void:
	nivel = 1
	xp = 0
	pontos = {"Dario": 0, "Celestina": 0, "Lira": 0, "Hilda": 0}
	habilidades = {"Dario": [], "Celestina": [], "Lira": [], "Hilda": []}
	equipado = {"arma": "espada_velha", "armadura": "", "amuleto": ""}
	mochila = {"pocao": 2, "espada_velha": 1}
	missoes = {}
	capitulos_feitos = []
	flags = {}
	dia = 1
	reino = "pedraluz"
	Jogo.nivel = 1
	Jogo.etapa = 0
	Jogo.moedas = 0
	Jogo.membros = []
	Jogo.cataclisma_usado = false
