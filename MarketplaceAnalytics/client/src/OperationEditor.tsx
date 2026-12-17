import { useState, type FormEvent } from 'react';

const parseMoney = (value: string) => {
	if (!/^\d+(?:\.\d{1,2})?$/.test(value)) throw Error('Укажите сумму с точностью до копеек');
	const [rub, fraction = ''] = value.split('.');
	const cents = BigInt(rub) * 100n + BigInt(fraction.padEnd(2, '0'));
	if (cents > 100000000000n) throw Error('Сумма превышает допустимый предел');
	return Number(cents);
};

type Props = {
	busy: boolean;
	setBusy: (value: boolean) => void;
	setError: (value: string) => void;
	load: () => Promise<void>;
	canReset: boolean;
};
export function OperationEditor({ busy, setBusy, setError, load, canReset }: Props) {
	const [kind, setKind] = useState('receipt');
	async function add(e: FormEvent<HTMLFormElement>) {
		e.preventDefault();
		const form = e.currentTarget;
		const d = new FormData(form),
			val = (k: string) => String(d.get(k) ?? ''),
			kopecks = (k: string) => parseMoney(val(k));
		setBusy(true);
		setError('');
		try {
			const res = await fetch('/api/operations', {
				method: 'POST',
				headers: { 'Content-Type': 'application/json', 'X-MARKET-Intent': 'write' },
				body: JSON.stringify({
					date: val('date'),
					kind,
					product: val('product'),
					market: kind === 'sale' ? val('market') : '',
					qty: Number(val('qty')),
					unit: kopecks('unit'),
					commission: kind === 'sale' ? kopecks('commission') : 0,
					logistics: kind === 'sale' ? kopecks('logistics') : 0,
					advertising: kind === 'sale' ? kopecks('advertising') : 0,
				}),
			});
			if (!res.ok) throw Error((await res.json().catch(() => ({}))).error ?? 'Не удалось сохранить операцию');
			form.reset();
			await load();
		} catch (e) {
			setError(String(e));
			setBusy(false);
		}
	}
	return (
		<section>
			<h2>Добавить операцию</h2>
			<form className="entry" onSubmit={add}>
				<label>
					Тип
					<select value={kind} onChange={(e) => setKind(e.target.value)}>
						<option value="receipt">Поступление</option>
						<option value="sale">Продажа</option>
					</select>
				</label>
				<label>
					Дата
					<input name="date" type="date" required defaultValue="2026-12-08" />
				</label>
				<label>
					Товар
					<select name="product">
						<option value="A">Товар А</option>
						<option value="B">Товар Б</option>
					</select>
				</label>
				{kind === 'sale' && (
					<label>
						Площадка
						<select name="market">
							<option>Ozon</option>
							<option>WB</option>
						</select>
					</label>
				)}
				<label>
					Количество
					<input type="number" name="qty" min="1" max="1000000" required defaultValue="1" />
				</label>
				<label>
					Цена за шт., ₽<input type="number" name="unit" min="0" step=".01" required />
				</label>
				{kind === 'sale' &&
					['commission', 'logistics', 'advertising'].map((x, i) => (
						<label key={x}>
							{['Комиссия, ₽', 'Логистика, ₽', 'Реклама, ₽'][i]}
							<input type="number" name={x} min="0" step=".01" defaultValue="0" required />
						</label>
					))}
				<button disabled={busy}>Сохранить и пересчитать</button>
			</form>
			<p className="muted">
				Расходы относятся ко всей продаже. Поступления одного дня обрабатываются до продаж. Налоги и общехозяйственные расходы
				исключены.
			</p>
			{canReset && (
				<button
					className="secondary"
					disabled={busy}
					onClick={async () => {
						if (!confirm('Восстановить исходный набор?')) return;
						setBusy(true);
						setError('');
						try {
							const res = await fetch('/api/reset', { method: 'POST', headers: { 'X-MARKET-Intent': 'write' } });
							if (!res.ok) throw Error('Сброс не выполнен');
							await load();
						} catch (e) {
							setError(String(e));
							setBusy(false);
						}
					}}
				>
					Сбросить демо
				</button>
			)}
		</section>
	);
}
