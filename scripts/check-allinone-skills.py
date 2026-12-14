"""Guard persisted identities, resource names and the single skill bootstrap."""
from pathlib import Path
import json
import re

root = Path(__file__).resolve().parents[1] / 'src/AllInOne'
player = root / 'Features/Player'
skills = player / 'Skills'
text = '\n'.join(p.read_text() for p in player.rglob('*.cs'))
for name, number in re.findall(r'(Hauling|Sailing|Taming) = (1500[678])', text):
    text = text.replace(f'base(SkillPairs.{name},', f'base({number},')
fixed = re.findall(r': base\((15\d{3}), "(\w+)", "(\w+)"\)', text)
names = 'vitality arcana endurance exploration fortitude hauling sailing taming'.split()
assert sorted(fixed) == [(str(i), name+'skill', name) for i, name in enumerate(names, 15001)], fixed
for identifier in ('animalwhisper', 'hauling', 'forging', 'voyager'):
    assert f'"midnightsfx.{identifier}"' in text, identifier
for old in (17876, 32776, 39487, 39004, 35846):
    assert f'(Skills.SkillType){old}' in text, old
assert not re.search(r'^namespace (?:BalrondExtraSkills|ImpactfulSkills)\b', text, re.M), 'separate skill systems'
assert 'new Harmony(' not in '\n'.join(p.read_text() for p in skills.rglob('*.cs')), 'second Harmony owner'
ext = (root / 'AllInOnePlugin.cs').read_text()
assert ext.count('SkillModule.Initialize(') == ext.count('SkillModule.Shutdown(') == 1
assert 'SkillModule.ResetSession()' in (root / 'Features/Network/Session.cs').read_text()
for asset in ['ImpactfulSkills.AssetsEmbedded.impactfulskills','BalrondExtraSkills.balrondextraskills']:
    assert (skills/'Assets'/asset).stat().st_size > 0
assert (root/'AllInOne.csproj').read_text().count('Include="Features/Player/Skills/Assets/*"') == 1
assert text.count('HarmonyPatch(typeof(Player), "GetTotalFoodValue")') == 1, 'duplicate stat hooks'
for prop in ['UseSkillFloors', 'UseCatchUpXp']:
    assert re.search(rf'bool {prop} => (?:AllInOne\.)?Settings.Ready', text), prop
for file in ['Jumping','Swimming','Running']:
    code = (skills / 'Movement' / (file + '.cs')).read_text()
    assert 'Settings.Ready' in code and 'Player.m_localPlayer.GetSkillFactor(Skills.SkillType.Jump)' not in code, file
assert 'OnServerReceiveXPRequest' not in (skills/'Configuration/PerkConfig.cs').read_text()
for locale in ('zh', 'en'):
    labels = json.loads((root / 'Localization/Translations' / f'{locale}.json').read_text())
    for first, second in [('15 - BES - Hauling','Hauling'), ('16 - BES - Sailing','Voyager'),
                          ('17 - BES - Taming','AnimalHandling'), ('30 - Vanilla - Pickaxes','Mining'),
                          ('31 - Vanilla - Wood Cutting','Woodcutting'), ('32 - Vanilla - Sneak','Sneak'),
                          ('33 - Vanilla - Farming & Foraging','Farming'), ('50 - Crafting','Crafting'), ('51 - Cooking','Cooking')]:
        assert labels[f'BalrondExtraSkills.{first}.group'] == labels[f'ImpactfulSkills.{second}.group'], (locale, first)
print('Skills registration, legacy identities, session lifetime and resources passed.')
