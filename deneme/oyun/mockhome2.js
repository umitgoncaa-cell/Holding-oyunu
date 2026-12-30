(function(){ const R = window.__mock.RPC, n = Date.now(), iso = (t) => new Date(t).toISOString();
  R.my_finance_summary = () => ({rev_24h: 550689, net_24h: 76858, rev_prev: 560000, net_prev: 78700, rev_30d: 16520675, net_30d: 2305735, company_value: 6052042});
  R.holding_news = () => ([
    {at: iso(n-4*60000), icon:'🏛️', text:'Aras holdingss · Erzincan çevre yolu ihalesini kazandı', amount: 237500000},
    {at: iso(n-12*60000), icon:'🌍', text:'Aras holdingss · Boğaz tüp geçidi projesini tamamladı', amount: 9800000000},
    {at: iso(n-40*60000), icon:'🏙️', text:'Ümit son 24 saatte 3 büyük satış yaptı', amount: 613842000},
    {at: iso(n-2*3600000), icon:'📉', text:'Gram altın son 24 saatte %5,6 düştü'},
    {at: iso(n-5*3600000), icon:'🌋', text:'İzmir · 5.2 büyüklüğünde deprem, 2 bina hasar gördü'}]);
})();
