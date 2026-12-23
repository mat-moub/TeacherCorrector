import { formatWeekday, today } from '../../format'

/** The top of the page, as pupils write it every morning: the date in cursive, underlined in red with a ruler. */
export function DayHeader({ title }: { title: string }) {
  return (
    <header className="-mt-4 mb-8 sm:-mt-8 lg:-mt-12 lg:mb-10">
      <div aria-hidden className="seyes absolute inset-x-0 top-0 h-[200px]" />
      <p className="relative h-[80px] pt-[40px] font-cursive text-[1.1875rem] leading-[40px] sm:text-[1.375rem]">
        <span className="relative top-[5px] border-b-2 border-margin pb-[2px]">{formatWeekday(today())}</span>
      </p>
      <h1 className="relative h-[120px] truncate pt-[40px] text-3xl leading-[40px] sm:text-[2.5rem]"><span className="relative top-[4px]">{title}</span></h1>
    </header>
  )
}
