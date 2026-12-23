import { Select } from '../../components/fields'
import { count } from '../../format'
import type { Filing } from './usePhotoPile'

/** How the photos of a pile are filed under the pupils. */
export function FilingChoice({ disabled, filing, onFiling, pagesPerCopy, onPagesPerCopy }:
  { disabled: boolean; filing: Filing; onFiling: (filing: Filing) => void; pagesPerCopy: number; onPagesPerCopy: (pages: number) => void }) {
  return (
    <>
      <div className="w-60">
        <Select label="Ranger les copies" disabled={disabled} value={filing} onChange={e => onFiling(e.target.value as Filing)}>
          <option value="name">Selon le nom sur la copie</option>
          <option value="order">Dans l’ordre de la classe</option>
        </Select>
      </div>
      <div className="w-44">
        <Select label="Pages par copie" disabled={disabled} value={pagesPerCopy} onChange={e => onPagesPerCopy(Number(e.target.value))}>
          {[1, 2, 3, 4].map(n => <option key={n} value={n}>{count(n, 'page')}</option>)}
        </Select>
      </div>
    </>
  )
}
