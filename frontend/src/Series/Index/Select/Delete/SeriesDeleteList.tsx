import React from 'react';
import Series from 'Series/Series';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';

interface SeriesDeleteListStyles {
  pathContainer: string;
  path: string;
  statistics: string;
  deleteFilesMessage: string;
}

interface SeriesDeleteListProps {
  series: Series[];
  showFileDetails: boolean;
  totalWorkFileCount: number;
  totalSizeOnDisk: number;
  styles: SeriesDeleteListStyles;
}

function SeriesDeleteList({
  series,
  showFileDetails,
  totalWorkFileCount,
  totalSizeOnDisk,
  styles,
}: SeriesDeleteListProps) {
  return (
    <>
      <ul>
        {series.map(({ id, title, path, statistics = {} }) => {
          const { fileCount = 0, sizeOnDisk = 0 } = statistics;

          return (
            <li key={id}>
              <span>{title}</span>

              {showFileDetails ? (
                <span>
                  <span className={styles.pathContainer}>
                    -<span className={styles.path}>{path}</span>
                  </span>

                  {fileCount ? (
                    <span className={styles.statistics}>
                      (
                      {translate('DeleteSeriesFolderWorkCount', {
                        workFileCount: fileCount,
                        size: formatBytes(sizeOnDisk),
                      })}
                      )
                    </span>
                  ) : null}
                </span>
              ) : null}
            </li>
          );
        })}
      </ul>

      {showFileDetails && totalWorkFileCount ? (
        <div className={styles.deleteFilesMessage}>
          {translate('DeleteSeriesFolderWorkCount', {
            workFileCount: totalWorkFileCount,
            size: formatBytes(totalSizeOnDisk),
          })}
        </div>
      ) : null}
    </>
  );
}

export default SeriesDeleteList;
