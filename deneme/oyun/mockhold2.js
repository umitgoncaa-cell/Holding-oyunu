(function(){
  const M = window.__mock, d = M.data, now = Date.now(), iso = (ms) => new Date(ms).toISOString();
  d.subsidiary_types = [
    {id:'beton',name:'Beton santrali',icon:'🏭',effect_key:'cost',per_level:0.03,max_level:5,base_price:25000000,min_tier:2,descr:'İnşaat maliyeti her seviyede %3 düşer',sort:1},
    {id:'lojistik',name:'Lojistik şirketi',icon:'🚚',effect_key:'speed',per_level:0.04,max_level:5,base_price:30000000,min_tier:2,descr:'İnşaat süresi her seviyede %4 kısalır',sort:3},
    {id:'emlak',name:'Emlak ofisi zinciri',icon:'🏷️',effect_key:'sale',per_level:0.03,max_level:5,base_price:20000000,min_tier:2,descr:'Satış geliri her seviyede %3 artar',sort:4},
    {id:'otel',name:'Otel işletmesi',icon:'🏨',effect_key:'daily',per_level:1000000,max_level:5,base_price:150000000,min_tier:4,descr:'Her seviye günde 1 Mn ₺ işletme geliri getirir',sort:8}];
  d.player_subsidiaries = [{player_id:'u1',type_id:'beton',level:2},{player_id:'u1',type_id:'emlak',level:1}];
  d.star_managers = [
    {id:'s_ayse',name:'Ayşe Kaya',title:'Satış direktörü',rarity:'nadir',effect_key:'sale',value:0.05,icon:'💼',descr:'Satış geliri +%5'},
    {id:'s_kemal',name:'Kemal Usta',title:'Efsane usta başı',rarity:'epik',effect_key:'speed',value:0.1,icon:'🛠️',descr:'İnşaat süresi -%10'},
    {id:'s_nur',name:'Nur Aydın',title:'Pazarlama dehası',rarity:'efsane',effect_key:'sale',value:0.12,icon:'🌟',descr:'Satış geliri +%12'},
    {id:'s_cem',name:'Cem Yıldız',title:'Kentsel dönüşüm uzmanı',rarity:'nadir',effect_key:'renewal',value:0.1,icon:'🤝',descr:'Kat maliklerini ikna şansı +%10'}];
  d.player_stars = [{player_id:'u1',star_id:'s_kemal',active:true},{player_id:'u1',star_id:'s_ayse',active:false}];
  d.live_events = [{id:1,title:'İnşaat Festivali',descr:'Tüm şantiyeler %20 daha hızlı',icon:'🏗️',effects:{speed:0.2},starts_at:iso(now-3600e3),ends_at:iso(now+40*3600e3)}];
  const pj = (d.projects || []).find((p) => p.status === 'insaat');
  d.project_decisions = pj ? [{id:7,project_id:pj.id,player_id:'u1',kind:'beton',title:'Beton tedarikçisi gecikti',body:'Hazır beton bugün gelmeyecek. Beklemek süreyi uzatır, başka tedarikçi pahalı.',
    options:[{label:'Bekle',desc:'Kalan süre %20 uzar',time:0.2},{label:'Pahalı tedarikçiden al',desc:'Maliyetin %1,5’i kadar ödeme',cost_rate:0.015}],default_choice:0,expires_at:iso(now+25*60e3),resolved_at:null}] : [];
  d.showcase_types = [{id:'hq1',name:'Plaza katında genel merkez',icon:'🏢',category:'merkez',price:5000000,reputation:10,descr:'İlk prestijli ofisin',sort:1},
    {id:'heli',name:'Şirket helikopteri',icon:'🚁',category:'arac',price:45000000,reputation:30,descr:'Şantiyeler arası hızlı ulaşım',sort:5},
    {id:'jet',name:'Şirket jeti',icon:'✈️',category:'arac',price:280000000,reputation:90,descr:'Uluslararası holdingin simgesi',sort:7}];
  d.player_showcase = [{player_id:'u1',item_id:'hq1'}];
  d.rivals = [{id:1,name:'Atlas Mega İnşaat',color:'#c5c9cc',strength:1.2,net_worth:3.6e9,wins:4,motto:'Dünyayı omuzlar'},{id:2,name:'Anka Yapı Holding',color:'#e06c4f',strength:1.15,net_worth:2.4e9,wins:2,motto:'Küllerinden doğan güç'},{id:3,name:'Kuzey Yıldızı Yapı',color:'#4fc39a',strength:0.8,net_worth:4.6e8,wins:0,motto:'Yönünü bilen müteahhit'}];
  d.city_managers = [{id:'cm1',player_id:'u1',city_id:1,name:'Hakan Aksoy',skill:72,level:3,xp:140,salary_monthly:620000,auto:true,buy_land:false,report:[{at:iso(now-9*60e3),text:'Yeni proje: Apartman (satılık)'}]}];
  d.general_managers = location.hash === '#nogm' ? [] : [{player_id:'u1',kind:'deneyimli',name:'Elif Şahin',skill:75,salary_monthly:450000,last_run_at:iso(now-20*60e3),
    settings:{reserve:2000000,build:true,mode:'auto',quality:'standart',buy_land:false,land_pct:30,repair:true,decisions:true,upgrade:false},
    report:[{at:iso(now-20*60e3),text:'Yeni proje başlatıldı: Apartman (kiralık)'},{at:iso(now-20*60e3),text:'Beton tedarikçisi gecikti: Pahalı tedarikçiden al'},{at:iso(now-80*60e3),text:'Hasarlı bina onarıldı'}]}];
  (d.tenders || []).forEach((t, i) => { if (i % 2 === 0) { t.rival_id = 1; t.rival_amount = t.estimated_cost * 0.85; } });
  Object.assign(M.RPC, { holding_overview: () => ({ value:{now:412500000,prev:398000000,share:412.5,prev_share:398,net_worth:310000000,history:[]}, subs:{daily:850000,rate:0.01,week:4200000},
    hq:{level:2,bonus:0.02,levels:[{level:1,name:'Kiralık ofis',icon:'🏠',cost:1e7,tier:1},{level:2,name:'Kendi ofis katın',icon:'🏢',cost:4e7,tier:2},{level:3,name:'Genel merkez binası',icon:'🏬',cost:1.2e8,tier:3},{level:4,name:'Holding kulesi',icon:'🏙️',cost:4e8,tier:4},{level:5,name:'Gökdelen genel merkez',icon:'🌆',cost:1.2e9,tier:5}]}, manager_slots:3, founder:true,
    board:{week_end:new Date(Date.now()+30*3600e3).toISOString(),goals:[{key:'build',title:'45 yeni proje başlat',target:45,progress:45,rep:45,dia:6,claimed:false},{key:'rent',title:'Kira geliri topla',target:18000000,progress:7400000,rep:45,dia:6,claimed:false},{key:'rep',title:'180 itibar kazan',target:180,progress:200,rep:45,dia:6,claimed:true}]} }),
    world_overview: () => { const six = location.hash.includes('t6'); return { tier: six?6:3, slots: six?2:0, title: six?'🌍 Uluslararası':null, fx:{USD:42.82,EUR:49.69}, done:3, distinct:2, total:11, catalog:[{id:'dubai',kind:'abroad',name:'Marina rezidansları',place:'Dubai',icon:'🇦🇪',min_tier:6,cost:1.2e9,hours:6,currency:'USD',reward:36e6,reputation:150,reward_try:1541476800,times:2},
      {id:'berlin',kind:'abroad',name:'Ofis kampüsü',place:'Berlin',icon:'🇩🇪',min_tier:6,cost:2e9,hours:8,currency:'EUR',reward:53e6,reputation:220,reward_try:2633803200,times:0},
      {id:'doha',kind:'abroad',name:'Spor kompleksi',place:'Doha',icon:'🇶🇦',min_tier:7,cost:5e9,hours:12,currency:'USD',reward:160e6,reputation:450,reward_try:6851008000,times:0},
      {id:'stadyum',kind:'mega',name:'Millî stadyum',place:'Türkiye',icon:'🏟️',min_tier:6,cost:1.5e9,hours:6,currency:'TRY',reward:1.95e9,reputation:250,reward_try:1.95e9,times:1},
      {id:'havalimani',kind:'mega',name:'Uluslararası havalimanı',place:'Türkiye',icon:'✈️',min_tier:6,cost:4e9,hours:12,currency:'TRY',reward:5.4e9,reputation:500,reward_try:5.4e9,times:0},
      {id:'ruzgar',kind:'energy',name:'Rüzgâr çiftliği',place:'Çanakkale',icon:'🌬️',min_tier:6,cost:1.8e9,hours:7,currency:'TRY',reward:2.4e9,reputation:240,reward_try:2.4e9,times:0,risk:0.15,note:'Rüzgâr iyi eserse kazanç artar'},
      {id:'metro',kind:'infra',name:'Metro hattı',place:'İstanbul',icon:'🚉',min_tier:6,cost:2.2e9,hours:8,currency:'TRY',reward:2.9e9,reputation:320,reward_try:2.9e9,times:0,risk:0},
      {id:'uzaylimani',kind:'mega',name:'Uzay limanı',place:'Türkiye',icon:'🚀',min_tier:8,cost:2e10,hours:24,currency:'TRY',reward:2.9e10,reputation:1200,reward_try:2.9e10,times:0}], active: six?[{id:'w1',project_id:'dubai',kind:'abroad',finish_at:new Date(Date.now()+2.4*3600e3).toISOString(),ready:false},{id:'w2',project_id:'stadyum',kind:'mega',finish_at:new Date(Date.now()-60e3).toISOString(),ready:true}]:[] }; },
    world_start: () => ({id:'w9'}), world_claim: () => ({payout:1.95e9,rate:1,currency:'TRY',reward:1.95e9,reputation:250,first:false,profit:4.5e8}),
    get_leaderboard: (p)=>({period:p.p_period,top:[{rank:1,company_name:'Anka Holding',net_worth:8.5e9,is_me:false,company_value:2.6e10,hq:4,title:'🌍 Uluslararası',world:3},{rank:2,company_name:'Ümit',net_worth:3.6e9,is_me:true,founder:true,company_value:5e9,hq:2,title:'🌍 Uluslararası',world:0},{rank:3,company_name:'Mavi Yapı',net_worth:2.1e8,is_me:false,company_value:3e8,hq:0}],me:{rank:2,net_worth:3.6e9,founder:true}}),
    upgrade_hq: () => ({level:3}), board_claim: () => ({rep:45,dia:6}), hire_city_manager: () => ({name:'Deneme Müdür',skill:60}), set_city_manager: () => null, fire_city_manager: () => null,
    heartbeat: () => null, client_ping: () => null, buy_subsidiary: () => ({level:1}), set_star_active: () => ({}), buy_showcase: () => ({}), hire_general_manager: () => ({}),
    set_manager_settings: (p) => p.p_settings, fire_general_manager: () => null, resolve_decision: () => ({result:'Süre %20 uzadı.'}), presale_project: () => ({cash:5000000}),
    demolish_project: () => ({fee:200000,plot_kept:true}), negotiate_renewal: () => ({ok:false,new:3,agreed:5,owners:9}) });
})();
