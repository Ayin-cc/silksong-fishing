"""data/fish_db.json → data/atlas.tsv：把鱼群分组换成中文地点，供图鉴内嵌。
一行一种鱼：id <TAB> 地点;地点… <TAB> 场景;场景…
  地点 = 名称|概率|1 表示岩浆池；场景 = 场景名|概率|1 表示岩浆池
地区和岛屿用游戏官方中文名，方位来自鱼群分组名（High/Low/Left…）。"""
import json, os, re
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
db = json.load(open(os.path.join(ROOT, 'data/fish_db.json'), encoding='utf-8'))

EXACT = {  # 场景 → 地点
 'bay_island_twins':'双子岛','bay_island_pillars':'大石柱群','bay_island_tavern':'咸壳酒馆','bay_island_clam':'蛤咬湾',
 'bay_island_test':'尖滩礁','bay_island':'加莫加','bay_island_basement':'加莫加·地下','bay_island_basement_03':'加莫加·地下',
 'bay_armada':'蓝血舰队','bay_mansion':'盐沫庄园','bay_mansion_basement':'盐沫庄园·地下','bay_open_sea':'地下海·外海',
 'bay_raft':'捕捞者木筏','bay_treasure_island':'孵育崖','bay_05':'苍湖·通往纺络湾的路','bay_06':'纺络湾·蛆池外围','dock_16':'深坞·靠髓骨洞窟','abyss_09':'深渊·靠深坞','dust_09':'罪途·靠腐汁泽',
 'room_forge':'匠心熔炉','bonegrave':'骸冢','sprintmaster_cave':'远野边际','crawl_02':'沙噬虫道','wisp_02':'火灵竹丛',
 'wisp_07':'火灵竹丛','aqueduct_05_festival':'蚤托邦','room_crowcourt_02':'鸦虫湖·室内','greymoor_15':'鸦虫湖','greymoor_15b':'鸦虫湖',
 'shadow_24':'腐汁泽·沙克拉导师处','shadow_weavehome':'腐汁泽·织巢','weave_05b':'阿特拉织巢','weave_11':'阿特拉织巢·上层',
 'bone_east_01':'深坞·上层','bone_east_12':'深坞·上层','bay_04':'腐汁泽·靠纺络湾',
}
PREFIX = [('bay_cave','溺亡海渊'),('bay_fort','劫掠者堡垒'),('bay_ship','无畏号'),('bay_','纺络湾'),('shadow_','腐汁泽'),('dust_','罪途'),
 ('greymoor_','灰沼'),('shellwood_','壳木林'),('arborium_','忆廊'),('hang_','高庭'),('peak_','雪灵山'),('slab_','罪石牢狱'),
 ('clover_','翠庭'),('weave_','阿特拉织巢'),('aqueduct_','腐殖渠'),('under_','大熔釜'),('bone_east','远野'),('bone_','髓骨洞窟'),
 ('dock_','深坞'),('abyss_','深渊'),('tut_','苔藓洞穴')]
SUB = {  # 分组名 → 方位
 'Bay Blue Island Left':'左岸','Bay Blue Island Right':'右岸','Bay Reef Left':'左侧','Bay Reef Mid':'中间','Bay Reef Right':'右侧',
 'Bay Fort Inside':'内部','Bay Kelp Deep':'最深处','Bay Kelp East':'东侧','Bay Kelp West':'西侧','Bay Kelp Entrance':'入口',
 'Bay Kelp Lower':'下层','Bay Kelp Upper':'上层','Bay Town':'港口','Citadel Towers High':'上层','Citadel Towers Low':'下层',
 'Greymoor High':'上层','Greymoor Low':'下层','Lava Cauldron Core':'核心','Lava Dock Low':'下层','Lava Dock Mid':'中层',
 'Lava Fields Left':'左侧','Lava Fields Right':'右侧','Lava Fields_Mid':'中部','Lava Marrow Left':'左侧','Lava Marrow Right':'右侧',
 'Moss Weave Low':'下层','Peak Core':'核心','Peak High':'上层','Peak Mid':'中层','Peak Low':'下层','Shakra Master Cave Outer':'洞外',
 'Shellwood High':'上层','Shellwood Low':'下层','Shellwood Under':'地下','Swamp Aqueduct High':'上层','Swamp Aqueduct Low':'下层',
 'Swamp Bilewater High':'上层','Swamp Bilewater Low':'下层','Swamp Bilewater Pens':'蛆池','Swamp Bilewater Pens Outer':'蛆池外围',
 'Swamp Bilewater Weavehome Salt':'咸水池','Swamp Sinners High':'上层','Swamp Sinners Mid':'中层','Swamp Sinners Low':'下层',
 'Memorium Shellwood':'壳木林展区','Memorium Verdania':'翠庭展区'}

def label(group, scene):
    if group == 'White Lake' and scene == 'aqueduct_05': return '蚤托邦'
    if group == 'Swamp Aqueduct High' and scene == 'aqueduct_05': return '腐殖渠·上层'
    base = EXACT.get(scene) or next((n for p, n in PREFIX if scene.startswith(p)), None)
    assert base, scene
    s = SUB.get(group)
    return base + '·' + s if s and '·' not in base and not (scene in EXACT and group.startswith(('Lava Dock', 'Swamp Sinners'))) else base

out = []
for f in db['fish']:
    loc, sc = {}, {}
    for g in f['groups']:
        if g['chance'] < 0.005: continue
        lava = g['name'].startswith('Lava')
        for s in g['spots']:
            for d, k in ((loc, label(g['name'], s['scene'])), (sc, s['scene'])):
                d[k, lava] = max(d.get((k, lava), 0), g['chance'])
    fmt = lambda d: ';'.join('%s|%.4f|%d' % (k[0], v, k[1]) for k, v in sorted(d.items(), key=lambda a: -a[1]))
    assert loc, f['zh']
    out.append('\t'.join((f['id'], fmt(loc), fmt(sc))))
open(os.path.join(ROOT, 'data/atlas.tsv'), 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
if __name__ == '__main__':
    zh = {f['id']: f['zh'] for f in db['fish']}
    for l in out:
        a = l.split('\t'); print(zh[a[0]], a[1].count(';') + 1, a[1][:170])
