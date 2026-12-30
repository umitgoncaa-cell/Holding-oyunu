(function(){
  const M = window.__mock, now = Date.now(), iso = (ms) => new Date(ms).toISOString();
  const old = M.RPC.start_project;
  M.RPC.start_project = (p) => {
    const d = M.data, id = 'p_pf' + Math.floor(Math.random()*1e6);
    (d.projects = d.projects || []).push({ id, company_id: p.p_company, plot_id: p.p_plot, type: p.p_type, floors: p.p_floors, quality_tier: p.p_quality, status: 'insaat', mode: p.p_mode, total_cost: 9e6, expected_revenue: 22e6, started_at: iso(now - 4*60e3), finish_at: iso(now + 50*60e3), archived: false, custom_name: null });
    const st = [['Hafriyat',.1],['Temel',.2],['Kaba inşaat',.35],['İnce işler',.25],['Peyzaj ve teslim',.1]]; let t = now - 4*60e3;
    d.project_stages = (d.project_stages||[]).concat(st.map(([n,f],i)=>{ t += f*54*60e3; return { project_id: id, stage: i+1, name: n, finish_at: iso(t) }; }));
    return id;
  };
  M.RPC.rename_project = (p) => { const pr = (M.data.projects||[]).find((x)=>x.id===p.p_project); if (pr) pr.custom_name = p.p_name; return p.p_name; };
  M.RPC.set_project_amenities = (p) => { const pr = (M.data.projects||[]).find((x)=>x.id===p.p_project); if (pr) pr.amenities = p.p_list; return { cost: 1 }; };
})();
