import React from 'react';
import Alert from 'Components/Alert';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import PageSectionContent from 'Components/Page/PageSectionContent';
import SectionHeading from 'Components/SectionHeading';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import useSourceCredits from './useSourceCredits';
import styles from './MetadataSources.module.css';

function MetadataSources() {
  const { data, isFetching, isFetched, error } = useSourceCredits();

  return (
    <PageSectionContent
      errorMessage={translate('MetadataSourcesLoadError')}
      error={error}
      isFetching={isFetching}
      isPopulated={isFetched}
    >
      {data.length ? (
        data.map((credit) => (
          <div key={credit.code} className={styles.container}>
            <div className={styles.icon}>
              {credit.iconUrl ? (
                <img
                  className={styles.image}
                  src={credit.iconUrl}
                  alt={credit.title}
                />
              ) : null}
            </div>

            <div className={styles.info}>
              <SectionHeading
                title={credit.title}
                description={
                  credit.text ? <InlineMarkdown data={credit.text} /> : null
                }
              />
            </div>
          </div>
        ))
      ) : (
        <Alert kind={kinds.INFO}>{translate('MetadataSourcesEmpty')}</Alert>
      )}
    </PageSectionContent>
  );
}

export default MetadataSources;
