import React, { useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import './style.css';
import { OperationEditor } from './OperationEditor';
type Row = {
	dimension: string;
	key: string;
	qty: number;
	revenue: number;
	cogs: number;
	expenses: number;
	profit: number;
	commission: number;
	logistics: number;
	advertising: number;
};
type Lot = { receiptId: number; date: string; qty: number; unit: number; value: number };
type Op = {
	id: number;
	date: string;
	kind: string;
	product: string;
	market: string;
	qty: number;
	unit: number;
	commission: number;
	logistics: number;
	advertising: number;
};
type Sale = Op & { revenue: number; cogs: number; expenses: number; profit: number; allocations: Lot[] };
type Report = {
	from: string;
	to: string;
	canReset: boolean;
	summary: Row[];
	sales: Sale[];
	stock: { product: string; qty: number; value: number; lots: Lot[] }[];
	receipts: Op[];
};
const money = (v: number) => {
	const cents = BigInt(v || 0),
		abs = cents < 0n ? -cents : cents;
	return (cents < 0n ? '−' : '') + (abs / 100n).toLocaleString('ru-RU') + ',' + String(abs % 100n).padStart(2, '0') + ' ₽';
};
const pct = (p: number, r: number) => (r ? ((100 * p) / r).toFixed(2).replace('.', ',') + '%' : '—');
const name = (x: string) => (x === 'A' ? 'Товар А' : x === 'B' ? 'Товар Б' : x);
const empty = { revenue: 0, cogs: 0, expenses: 0, profit: 0, qty: 0, commission: 0, logistics: 0, advertising: 0 };
function App() {
	const [from, setFrom] = useState('2026-12-01'),
		[to, setTo] = useState('2026-12-31'),
		[report, setReport] = useState<Report | null>(null),
		[error, setError] = useState(''),
		[busy, setBusy] = useState(false),
		[expanded, setExpanded] = useState<number | null>(null);
	async function load(a = from, b = to) {
		setBusy(true);
		setError('');
		try {
			const res = await fetch('/api/report?' + new URLSearchParams({ from: a, to: b }));
			const j = await res.json();
			if (!res.ok) throw Error(j.error ?? 'Не удалось получить отчёт');
			setReport(j);
		} catch (e) {
			setError(String(e));
		} finally {
			setBusy(false);
		}
	}
	useEffect(() => {
		load();
	}, []);
	const total = report?.summary.find((x) => x.dimension === 'total') ?? empty,
		stock = report?.stock.reduce((a, b) => a + b.value, 0) ?? 0;
	function breakdown(dim: string, title: string) {
		return (
			<section>
				<h2>{title}</h2>
				<div className="scroll">
					<table>
						<thead>
							<tr>
								<th>Группа</th>
								<th>Выручка</th>
								<th>FIFO</th>
								<th>Расходы</th>
								<th>Прибыль</th>
								<th>Маржа</th>
							</tr>
						</thead>
						<tbody>
							{report?.summary
								.filter((x) => x.dimension === dim)
								.map((x) => (
									<tr key={x.key}>
										<td>{name(x.key)}</td>
										<td>{money(x.revenue)}</td>
										<td>{money(x.cogs)}</td>
										<td>{money(x.expenses)}</td>
										<td className={x.profit >= 0 ? 'positive' : 'negative'}>{money(x.profit)}</td>
										<td>{pct(x.profit, x.revenue)}</td>
									</tr>
								))}
						</tbody>
					</table>
				</div>
			</section>
		);
	}
	return (
		<>
			<header>
				<div>
					<strong>MARKET</strong>
					<span> / Управленческая аналитика</span>
				</div>
				<span className="tag">Локальный прототип · тестовые данные</span>
			</header>
			<main>
				<div className="intro">
					<div>
						<h1>Финансовый обзор</h1>
						<p>Маркетплейсы Ozon и Wildberries · единый товарный учёт</p>
					</div>
					<form
						className="filter"
						onSubmit={(e) => {
							e.preventDefault();
							load();
						}}
					>
						<label>
							Начало
							<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} required />
						</label>
						<label>
							Конец
							<input type="date" value={to} onChange={(e) => setTo(e.target.value)} required />
						</label>
						<button disabled={busy}>Применить</button>
					</form>
				</div>
				{error && (
					<div role="alert" className="error">
						{error}
					</div>
				)}
				<p role="status" className="muted">
					{busy ? 'Обновление… ' : ''}{report ? 'Отчёт: ' + report.from + ' — ' + report.to : 'Отчёт ещё не получен'}
				</p>
				<div className="kpis">
					{[
						['Выручка', money(total.revenue)],
						['Себестоимость FIFO', money(total.cogs)],
						['Расходы', money(total.expenses)],
						['Прибыль', money(total.profit)],
						['Маржинальность', pct(total.profit, total.revenue)],
						['Остатки на конец', money(stock)],
					].map(([l, v]) => (
						<article key={l}>
							<small>{l}</small>
							<b>{report ? v : '—'}</b>
						</article>
					))}
				</div>
				{report && report.summary.length === 0 && <p className="muted">В этом периоде нет продаж.</p>}
				<div className="cols">
					{breakdown('product', 'Эффективность товаров')}
					{breakdown('market', 'Эффективность площадок')}
				</div>
				<section>
					<h2>Расходы по типам</h2>
					<div className="costs">
						{[
							['Комиссия', total.commission],
							['Логистика', total.logistics],
							['Реклама', total.advertising],
						].map(([k, v]) => (
							<div key={String(k)}>
								<span>{k}</span>
								<progress max={Math.max(total.expenses, 1)} value={Number(v)} />
								<b>{money(Number(v))}</b>
							</div>
						))}
					</div>
				</section>
				<section>
					<h2>Остатки и партии на конец периода</h2>
					<div className="scroll">
						<table>
							<thead>
								<tr>
									<th>Товар</th>
									<th>Количество</th>
									<th>Стоимость</th>
									<th>Оставшиеся партии</th>
								</tr>
							</thead>
							<tbody>
								{report?.stock.map((x) => (
									<tr key={x.product}>
										<td>{name(x.product)}</td>
										<td>{x.qty}</td>
										<td>{money(x.value)}</td>
										<td>{x.lots.map((l) => l.date + ' · ' + l.qty + ' × ' + money(l.unit)).join('; ') || '—'}</td>
									</tr>
								))}
							</tbody>
						</table>
					</div>
				</section>
				<section>
					<h2>Продажи и детализация FIFO</h2>
					<p className="muted">Нажмите на продажу, чтобы увидеть списание партий и расходы.</p>
					<div className="scroll">
						<table>
							<thead>
								<tr>
									<th>Дата</th>
									<th>Площадка</th>
									<th>Товар</th>
									<th>Шт.</th>
									<th>Выручка</th>
									<th>FIFO</th>
									<th>Расходы</th>
									<th>Прибыль</th>
								</tr>
							</thead>
							<tbody>
								{report?.sales.map((s) => (
									<React.Fragment key={s.id}>
										<tr>
											<td>
												<button className="link" onClick={() => setExpanded(expanded === s.id ? null : s.id)} aria-expanded={expanded === s.id}>
													{expanded === s.id ? '−' : '+'} {s.date}
												</button>
											</td>
											<td>{s.market}</td>
											<td>{name(s.product)}</td>
											<td>{s.qty}</td>
											<td>{money(s.revenue)}</td>
											<td>{money(s.cogs)}</td>
											<td>{money(s.expenses)}</td>
											<td>{money(s.profit)}</td>
										</tr>
										{expanded === s.id && (
											<tr className="detail">
												<td colSpan={8}>
													{s.allocations.map((l) => (
														<div key={l.receiptId}>
															Партия #{l.receiptId}, {l.date}: {l.qty} × {money(l.unit)} = {money(l.value)}
														</div>
													))}
													<div>
														Комиссия {money(s.commission)} · Логистика {money(s.logistics)} · Реклама {money(s.advertising)}
													</div>
												</td>
											</tr>
										)}
									</React.Fragment>
								))}
							</tbody>
						</table>
					</div>
				</section>
				<section>
					<h2>Поступления</h2>
					<div className="scroll">
						<table>
							<thead>
								<tr>
									<th>Дата</th>
									<th>Товар</th>
									<th>Шт.</th>
									<th>Цена закупки</th>
									<th>Стоимость</th>
								</tr>
							</thead>
							<tbody>
								{report?.receipts.map((o) => (
									<tr key={o.id}>
										<td>{o.date}</td>
										<td>{name(o.product)}</td>
										<td>{o.qty}</td>
										<td>{money(o.unit)}</td>
										<td>{money(o.qty * o.unit)}</td>
									</tr>
								))}
							</tbody>
						</table>
					</div>
				</section>
				<OperationEditor busy={busy} setBusy={setBusy} setError={setError} load={load} canReset={report?.canReset ?? false} />
			</main>
			<footer>MARKET · демонстрационные данные · FIFO по товару, общий склад</footer>
		</>
	);
}
createRoot(document.getElementById('root')!).render(<App />);
