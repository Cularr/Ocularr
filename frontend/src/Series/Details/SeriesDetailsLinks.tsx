import React, { useMemo } from 'react';
import Icon from 'Components/Icon';
import ClipboardButton from 'Components/Link/ClipboardButton';
import Link from 'Components/Link/Link';
import Tooltip from 'Components/Tooltip/Tooltip';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import { ExternalLink } from 'Series/Series';
import translate from 'Utilities/String/translate';
import styles from './SeriesDetailsLinks.module.css';

interface SeriesDetailsLinksProps {
  externalLinks: ExternalLink[];
}

function getLinkKey(link: ExternalLink) {
  return link.url ?? `${link.name}:${link.externalId}`;
}

function SeriesDetailsLinkText({
  url,
  children,
}: {
  url?: string;
  children?: string;
}) {
  if (!url) {
    return (
      <span className={styles.text} title={children}>
        {children}
      </span>
    );
  }

  return (
    <Link className={styles.link} to={url} title={children}>
      {children}
    </Link>
  );
}

function SeriesDetailsLinkGroup({ links }: { links: ExternalLink[] }) {
  return (
    <div className={styles.flyout}>
      <div className={styles.flyoutTitle}>{links[0].name}</div>

      {links.map((link) => (
        <div key={getLinkKey(link)} className={styles.linkBlock}>
          <SeriesDetailsLinkText url={link.url}>
            {link.externalId || link.url}
          </SeriesDetailsLinkText>

          {link.externalId ? (
            <ClipboardButton
              className={styles.copyButton}
              value={`${link.externalId}`}
              title={translate('CopyToClipboard')}
              kind={kinds.DEFAULT}
              size={sizes.SMALL}
            />
          ) : null}
        </div>
      ))}
    </div>
  );
}

function SeriesDetailsLinks({ externalLinks }: SeriesDetailsLinksProps) {
  const groups = useMemo(() => {
    const sorted = [...externalLinks].sort(
      (a, b) =>
        Number(!a.url) - Number(!b.url) ||
        Number(!a.externalId) - Number(!b.externalId)
    );

    const byName = new Map<string, ExternalLink[]>();

    sorted.forEach((link) => {
      const group = byName.get(link.name);

      if (group) {
        group.push(link);
      } else {
        byName.set(link.name, [link]);
      }
    });

    return [...byName.values()];
  }, [externalLinks]);

  return (
    <div className={styles.links}>
      {groups.map((links) => {
        const [link] = links;

        return (
          <div key={link.name} className={styles.linkBlock}>
            <SeriesDetailsLinkText url={link.url}>
              {link.name}
            </SeriesDetailsLinkText>

            {links.length > 1 ? (
              <Tooltip
                accessibleLabel={translate('CountLinks', {
                  count: links.length,
                })}
                anchor={
                  <span className={styles.count}>
                    {links.length}
                    <Icon name={icons.PAGE_NEXT} size={11} />
                  </span>
                }
                contentRole="dialog"
                tooltip={<SeriesDetailsLinkGroup links={links} />}
                kind={kinds.DEFAULT}
                position={tooltipPositions.RIGHT}
              />
            ) : null}

            {links.length === 1 && link.externalId ? (
              <ClipboardButton
                className={styles.copyButton}
                value={`${link.externalId}`}
                title={translate('CopyToClipboard')}
                kind={kinds.DEFAULT}
                size={sizes.SMALL}
                label={link.externalId}
              />
            ) : null}
          </div>
        );
      })}
    </div>
  );
}

export default SeriesDetailsLinks;
