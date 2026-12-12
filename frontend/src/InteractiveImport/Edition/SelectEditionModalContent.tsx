import { useQueryClient } from '@tanstack/react-query';
import React from 'react';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import InteractiveImport from 'InteractiveImport/InteractiveImport';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import translate from 'Utilities/String/translate';
import { EditionChoice } from 'Work/getEditionSource';
import getListedOccupants from './getListedOccupants';
import SelectEditionRow from './SelectEditionRow';

export interface SelectEditionModalContentProps {
  modalTitle: string;
  choices: EditionChoice[];
  editionId?: number;
  ownWorkFileIds: number[];
  ownItemIds: number[];
  isExistingFile: boolean;
  chapterTerm?: string;
  onEditionSelect(editionId: number): unknown;
  onModalClose(): void;
}

function SelectEditionModalContent({
  modalTitle,
  choices,
  editionId,
  ownWorkFileIds,
  ownItemIds,
  isExistingFile,
  chapterTerm,
  onEditionSelect,
  onModalClose,
}: SelectEditionModalContentProps) {
  const listed = useQueryClient()
    .getQueriesData<InteractiveImport[]>({ queryKey: ['/manualimport'] })
    .flatMap(([, data]) => data ?? []);
  const listedFileIds = listed.flatMap(({ workFileId }) =>
    workFileId ? [workFileId] : []
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('SelectEditionModalTitle', { modalTitle })}
      </ModalHeader>

      <ModalBody>
        {choices.map(({ edition, volumes }) => (
          <SelectEditionRow
            key={edition.id}
            editionId={edition.id}
            name={getEditionName(edition, chapterTerm)}
            isSelected={edition.id === editionId}
            workFileIds={[
              ...new Set(volumes.flatMap(({ workFileIds }) => workFileIds)),
            ].filter(
              (id) =>
                !ownWorkFileIds.includes(id) && !listedFileIds.includes(id)
            )}
            listedFileNames={getListedOccupants(
              listed,
              volumes.map(({ id }) => id),
              ownItemIds
            ).map(({ relativePath }) => relativePath)}
            isExistingFile={isExistingFile}
            onEditionSelect={onEditionSelect}
          />
        ))}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default SelectEditionModalContent;
