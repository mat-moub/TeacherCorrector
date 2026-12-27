import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import { useLoad } from '../../useLoad'
import { linkClass } from './linkClass'

/** What the application keeps, who sees it and how to remove it. Any change in what is stored or sent must be written here. */
export function PersonalData() {
  const { data } = useLoad(api.accountOptions)
  return (
    <main className="mx-auto max-w-2xl px-5 py-10 sm:py-14">
      <h1 className="text-3xl leading-tight sm:text-4xl">Vos données et celles de vos élèves</h1>
      <p className="mt-3 text-lg text-pencil">Vos élèves sont mineurs. Voici ce que TeacherCorrector garde, qui le voit et comment l’effacer.</p>
      <Part title="Avant d’envoyer de vraies copies">
        <p>Informez votre chef d’établissement. Dans une école publique, c’est la direction académique qui autorise une application utilisant des données d’élèves : un enseignant ne le décide pas seul.</p>
        <p>En attendant, les copies d’exemple permettent de tout essayer avec des élèves inventés.</p>
      </Part>
      <Part title="Ce qui est gardé">
        <ul className="grid list-disc gap-1 pl-5">
          <li>Pour vous : votre nom, votre adresse e-mail et votre mot de passe, sous une forme qui ne permet pas de le lire.</li>
          <li>Pour chaque élève : son nom, les photos de ses copies, le texte et les calculs lus, avant et après vos corrections, les mots difficiles à lire, les cadres qui découpent ses pages de maths, ses erreurs, ses réponses justes ou fausses et ses notes.</li>
        </ul>
        <p>Ces données servent à corriger les copies et à suivre la classe : ses moyennes et ses erreurs fréquentes sont calculées à partir des notes que vous validez.</p>
      </Part>
      <Part title="Qui les voit">
        <ul className="grid list-disc gap-1 pl-5">
          <li>Vous, et personne d’autre tant que vous n’êtes pas rattaché à une école.</li>
          <li>Le chef d’établissement de l’école que vous rejoignez, jusqu’à ce que vous la quittiez.</li>
          <li>L’administrateur voit dans l’application les comptes des enseignants, pas leurs élèves ni leurs copies.</li>
        </ul>
      </Part>
      <Part title="Où elles sont envoyées">
        <ul className="grid list-disc gap-1 pl-5">
          <li>Les photos et les textes des copies sont envoyés à des services d’intelligence artificielle hébergés par Microsoft Azure, qui lisent l’écriture et proposent le type de chaque erreur. En maths, la photo est aussi envoyée découpée, un exercice à la fois ; ces morceaux ne sont pas gardés. Un cadre que vous changez est envoyé à nouveau. Vous validez toujours la note.</li>
          <li>Quand vous photographiez le texte d’une dictée, ou un exercice de maths pour en tirer le corrigé, la photo entière est envoyée aux mêmes services, qui y cherchent ce qu’il faut lire ; puis seuls les cadres que vous gardez sont lus. Cette photo n’est pas gardée. Si c’est la copie d’un élève, cachez son nom avant de la photographier. Vous pouvez aussi faire chercher la fiche de maths sur les copies : une ou deux copies par fiche sont alors envoyées à nouveau aux mêmes services.</li>
          <li>Votre adresse e-mail est envoyée à Brevo, qui achemine nos messages.</li>
        </ul>
      </Part>
      <Part title="Combien de temps">
        <p>Jusqu’à ce que vous les supprimiez. Effacer une copie, un élève ou un devoir efface aussi ses photos. Changer la photo d’une page efface l’ancienne et son texte. Supprimer votre compte, depuis la page « Compte », efface tout ce qu’il contient.</p>
      </Part>
      <Part title="Si vous essayez sans compte">
        <ul className="grid list-disc gap-1 pl-5">
          <li>L’essai garde le texte dicté, les photos de trois copies au plus, le texte lu, les erreurs et les notes. Les photos et les textes sont envoyés aux mêmes services de Microsoft Azure. Il ne demande aucun nom : cachez ceux des élèves avant de photographier.</li>
          <li>Tout est effacé dès que vous choisissez « Terminer et effacer », sinon au bout de deux heures. Si le site est alors en veille, l’effacement a lieu à son réveil.</li>
          <li>Pour limiter le nombre d’essais, l’adresse de votre réseau et un numéro tiré au hasard sont gardés jusqu’à la fin de ces deux heures, même si vous effacez l’essai avant. Votre navigateur garde ce numéro dans un cookie pendant 30 minutes.</li>
        </ul>
      </Part>
      <Part title="Vos droits">
        <p>
          Vous et les familles pouvez demander à consulter, corriger ou effacer ces données. {data?.contact
            ? <>Écrivez à <a href={`mailto:${data.contact}`} className="font-semibold break-words underline underline-offset-4">{data.contact}</a>.</>
            : 'Adressez-vous à l’administrateur de TeacherCorrector.'} En cas de désaccord, vous pouvez saisir la CNIL.
        </p>
      </Part>
      <p className="mt-8"><Link to="/" className={linkClass}>Revenir à TeacherCorrector</Link></p>
    </main>
  )
}

const Part = ({ title, children }: { title: string; children: ReactNode }) => (
  <section className="mt-8 grid gap-2">
    <h2 className="text-xl">{title}</h2>
    {children}
  </section>
)
