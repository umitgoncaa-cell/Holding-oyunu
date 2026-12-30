(function(){ const R = window.__mock.RPC, iso=(t)=>new Date(t).toISOString(), n=Date.now();
R.competition = (p) => p.p_section==='arena' ? {city_id:1,city:'İstanbul',leaders:2,
  top:[{name:'Ege İNŞAAT',me:false,score:5568,buildings:31,rent:1074042382,tier:7},{name:'Kuzey İnşaat',me:true,score:3225,buildings:7,rent:1880613,tier:5},{name:'Aras Holding',me:false,score:228,buildings:5,rent:68537583,tier:8},{name:'Selin İnşaat',me:false,score:202,buildings:22,rent:18098891,tier:2}],
  mine:[{city_id:17,city:'Sivas',score:15,rank:1,count:1},{city_id:40,city:'Kırşehir',score:9,rank:1,count:2},{city_id:1,city:'İstanbul',score:3225,rank:2,count:7}]}
 : p.p_section==='tenders' ? {my_week:{bids:6,wins:2}, list:[
   {title:'Ankara aile sağlığı merkezi',city:'Ankara',estimated:12800000,bids:3,closes_at:iso(n-20*60e3),winner:'Aras Holding',winner_kind:'player',amount:12160000,my_bid:12500000},
   {title:'Bursa ilkokul inşaatı',city:'Bursa',estimated:32000000,bids:2,closes_at:iso(n-2*36e5),winner:'Kuzey İnşaat',winner_kind:'me',amount:30590000,my_bid:30590000},
   {title:'İzmir köprü onarımı',city:'İzmir',estimated:54000000,bids:4,closes_at:iso(n-5*36e5),winner:'Anadolu Yapı A.Ş.',winner_kind:'rival',amount:49800000,my_bid:null},
   {title:'Sivas spor salonu',city:'Sivas',estimated:9000000,bids:0,closes_at:iso(n-9*36e5),winner:null,winner_kind:'none',amount:null,my_bid:null}],
   top_week:[{name:'Aras Holding',wins:7,kind:'player'},{name:'Anadolu Yapı A.Ş.',wins:4,kind:'rival'},{name:'Kuzey İnşaat',wins:2,kind:'me'}]}
 : {rent:[{name:'Aras Holding',v:2360296273,me:false},{name:'Kuzey İnşaat',v:248574193,me:true}],buildings:[{name:'Ege İNŞAAT',v:31,me:false}],tenders:[{name:'Aras Holding',v:40,me:false}],delivered_week:[{name:'Selin İnşaat',v:12,me:false}],cities:[{name:'Aras Holding',v:10,me:false}]};
})();
