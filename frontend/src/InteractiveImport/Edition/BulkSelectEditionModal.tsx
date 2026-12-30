import React, { useCallback, useMemo } from 'react';
import Modal from 'Components/Modal/Modal';
import InteractiveImport from 'InteractiveImport/InteractiveImport';
import {
  getVolumeWorks,
  getWorksEditionId,
} from 'InteractiveImport/Volume/getVolumeSelection';
import { useSingleSeries } from 'Series/useSeries';
import { EditionChoice, getEditionChoices } from 'Work/getEditionSource';
import useWorks from 'Work/useWorks';
import SelectEditionModalContent from './SelectEditionModalContent';
import useChangeEdition from './useChangeEdition';

interface BulkSelectEditionModalContentProps {
  items: InteractiveImport[];
  modalTitle: string;
  onReprocessItems(ids: number[]): void;
  onModalClose(): void;
}

function BulkSelectEditionModalContent({
  items,
  modalTitle,
  onReprocessItems,
  onModalClose,
}: BulkSelectEditionModalContentProps) {
  const itemSeries = items[0]?.series;
  const series = useSingleSeries(itemSeries?.id) ?? itemSeries;
  const isSingleSeries = items.every(
    (item) => item.series?.id === itemSeries?.id
  );
  const { data: allWorks } = useWorks(
    { seriesId: isSingleSeries ? series?.id : undefined },
    { isShared: false }
  );
  const changeEdition = useChangeEdition();

  const choices = useMemo(() => {
    if (!series || !isSingleSeries || !allWorks.length) {
      return [];
    }

    return (
      items.reduce<EditionChoice[] | undefined>((acc, item) => {
        const itemChoices = getEditionChoices(
          series,
          allWorks,
          getVolumeWorks(item.works).map(({ id }) => id)
        );

        return (acc ?? itemChoices).flatMap((choice) => {
          const match = itemChoices.find(
            ({ edition }) => edition.id === choice.edition.id
          );

          return match
            ? [
                {
                  edition: choice.edition,
                  volumes: acc
                    ? [...choice.volumes, ...match.volumes]
                    : match.volumes,
                },
              ]
            : [];
        });
      }, undefined) ?? []
    );
  }, [series, isSingleSeries, allWorks, items]);

  const editionIds = series
    ? [
        ...new Set(
          items.map((item) =>
            getWorksEditionId(series, item.works, item.editionId)
          )
        ),
      ]
    : [];

  const handleEditionSelect = useCallback(
    (editionId: number) => {
      if (series) {
        onReprocessItems(changeEdition(items, series, allWorks, editionId));
      }

      onModalClose();
    },
    [series, items, allWorks, changeEdition, onReprocessItems, onModalClose]
  );

  return (
    <SelectEditionModalContent
      choices={choices}
      editionId={editionIds.length === 1 ? editionIds[0] : undefined}
      ownWorkFileIds={items.flatMap(({ workFileId }) =>
        workFileId ? [workFileId] : []
      )}
      ownItemIds={items.map(({ id }) => id)}
      isExistingFile={items.some(({ workFileId }) => !!workFileId)}
      chapterTerm={series?.chapterTerm}
      modalTitle={modalTitle}
      onEditionSelect={handleEditionSelect}
      onModalClose={onModalClose}
    />
  );
}

interface BulkSelectEditionModalProps
  extends BulkSelectEditionModalContentProps {
  isOpen: boolean;
}

function BulkSelectEditionModal({
  isOpen,
  onModalClose,
  ...otherProps
}: BulkSelectEditionModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <BulkSelectEditionModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default BulkSelectEditionModal;
