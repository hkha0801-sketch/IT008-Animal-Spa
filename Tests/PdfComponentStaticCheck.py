from pathlib import Path
import re
import xml.etree.ElementTree as ET
root = Path(__file__).resolve().parents[1]
base = root / 'Components'
ns = '{http://schemas.microsoft.com/winfx/2006/xaml}'
for name in ['CATEGORY','SERVICE_LIST','SERVICE_DETAIL','BOOKING']:
    xaml = base / (name+'.xaml')
    xml = ET.parse(xaml)
    source = '\n'.join(f.read_text(encoding='utf-8') for f in base.glob(name+'*.cs'))
    assert xml.getroot().get(ns+'Class') == 'Animal_Spa.Components.'+name
    assert re.search(r'partial class '+name+r'\b',source)
    for n in xml.iter():
        for key in ['Click','Loaded','SelectionChanged','TextChanged']:
            if key in n.attrib:
                assert re.search(r'\b'+n.attrib[key]+r'\s*\(',source), (name,n.attrib[key])
        src=n.get('Source','')
        if src.startswith('/Animal-Spa;component/'):
            assert (root / src.split(';component/',1)[1]).is_file(), src
    print('PASS:',name,'class, handlers, literal assets')
assert not (base/'ServiceView.xaml').exists()
for role in ['Receptionist','Customer']:
    assert '<components:SERVICE_LIST' in (root/f'Views/{role}/{role}Dashboard.xaml').read_text()
assert 'result.LoadBooking(created)' in (root/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
print('PASS: renamed references and post-save route')
