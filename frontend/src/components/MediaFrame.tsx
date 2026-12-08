interface Props {
  src: string
  className?: string
  alt?: string
  /** "Author · License", shown small over the picture (licenses such as CC BY-SA require it). */
  credit?: string | null
}

/** A picture in a fixed square frame: it never stretches; other proportions get margins. */
export function MediaFrame({ src, className, alt = '', credit }: Props) {
  return (
    <div className={`media-frame ${className ?? ''}`}>
      <img src={src} alt={alt} draggable={false} />
      {credit && <small className="media-frame__credit">{credit}</small>}
    </div>
  )
}
